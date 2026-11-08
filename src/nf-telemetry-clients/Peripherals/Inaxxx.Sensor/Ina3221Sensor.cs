using Iot.Device.Adc;
using nanoFramework.Hardware.Esp32;
using System;
using System.Device.I2c;
using System.Diagnostics;
using System.Threading;
using TelemetryStash.Shared;

namespace TelemetryStash.Inaxxx.Sensor
{
    public class Ina3221Sensor : IDisposable
    {
        private readonly object _syncRoot = new object();
        private readonly TimeSpan _notificationInterval;
        private readonly string[] _tags;
        private readonly int _i2cAddress;
        private Timer _notificationTimer;
        private Ina3221 _ina3221;
        private bool _disposed;

        public Ina3221Sensor(InaxxxSensorSettings settings, TimeSpan notificationInterval, string[] tags,
            int i2cAddress = Ina3221.DefaultI2cAddress)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (notificationInterval.TotalMilliseconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(notificationInterval), "Notification interval must be positive.");
            }

            if (i2cAddress < 0x40 || i2cAddress > 0x43)
            {
                throw new ArgumentOutOfRangeException(nameof(i2cAddress), "INA3221 addresses range from 0x40 to 0x43.");
            }

            Configuration.SetPinFunction(settings.DataPin, DeviceFunction.I2C1_DATA);
            Configuration.SetPinFunction(settings.ClockPin, DeviceFunction.I2C1_CLOCK);

            _notificationInterval = notificationInterval;
            _tags = tags;
            _i2cAddress = i2cAddress;
        }

        /// <summary>
        /// Initializes all three channels and starts the notification timer.
        /// </summary>
        public void Start()
        {
            lock (_syncRoot)
            {
                InitSensor();
                _notificationTimer ??= new Timer(OnNotificationEvent, null, _notificationInterval, _notificationInterval);
            }
        }

        public void Stop()
        {
            lock (_syncRoot)
            {
                _notificationTimer?.Dispose();
                _notificationTimer = null;
            }
        }

        public void InitSensor()
        {
            lock (_syncRoot)
            {
                if (_ina3221 != null)
                {
                    return;
                }

                _ina3221 = new Ina3221(new I2cConnectionSettings(1, _i2cAddress));
                _ina3221.Reset();
                _ina3221.EnabledChannels = Ina3221Channels.Channel1;
                _ina3221.BusVoltageConversionTime = Ina3221ConversionTime.Microseconds1100;
                Thread.Sleep(100);
            }
        }

        public bool TryReadVoltage(int channel, out double volts, out double amps, out double power)
        {
            lock (_syncRoot)
            {
                try
                {
                    volts = _ina3221.ReadBusVoltage(channel).Volts;

                    amps = _ina3221.ReadCurrent(channel, 0.025d).Amperes;
                    var shuntVoltage = _ina3221.ReadShuntVoltage(channel).Volts;
                    power = _ina3221.ReadPower(channel, 0.025d).Watts;

                    return true;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed reading {nameof(Ina3221Sensor)} channel {channel}");
                    Debug.WriteLine(ex.ToString());
                    volts = double.NaN;
                    amps = double.NaN;
                    power = double.NaN;
                    return false;
                }
            }
        }

        private void OnNotificationEvent(object state)
        {
            RegisterSet registerSet;
            lock (_syncRoot)
            {
                if (_notificationTimer == null)
                {
                    return;
                }

                if (!TryReadVoltage(channel: 1, out var volts1, out var amps1, out var power1))
                {
                    return;
                }

                registerSet = new RegisterSet
                {
                    Identifier = "Ina3221",
                    Tags = _tags,
                    Registers = new Register[]
                    {
                        new ("Volts1", volts1, DecimalPrecision.One),
                        new ("Amps1", amps1, DecimalPrecision.Two),
                        new ("Power1", power1, DecimalPrecision.Two)
                    }
                };
            }

            DataReceived?.Invoke(registerSet);
        }

        public void Dispose()
        {
            lock (_syncRoot)
            {
                Stop();
                _ina3221?.Dispose();
                _ina3221 = null;
                _disposed = true;
            }
        }

        public delegate void DataReceivedEventHandler(RegisterSet registerSet);
        public event DataReceivedEventHandler DataReceived;
    }
}
