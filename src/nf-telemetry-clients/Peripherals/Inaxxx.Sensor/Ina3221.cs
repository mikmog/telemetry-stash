using System;
using System.Buffers.Binary;
using System.Device.I2c;
using System.Device.Model;
using System.Threading;
using UnitsNet;

namespace Iot.Device.Adc
{
    /// <summary>
    /// Three-channel INA3221 shunt-voltage and bus-voltage monitor.
    /// </summary>
    [Interface("INA3221 three-channel current and voltage monitor")]
    public class Ina3221 : IDisposable
    {
        public const int DefaultI2cAddress = 0x40;
        public const int ChannelCount = 3;

        private I2cDevice _i2cDevice;
        private readonly bool _disposeI2cDevice;

        /// <summary>
        /// Creates a monitor using an externally owned I2C device.
        /// </summary>
        /// <remarks>The supplied I2C device is not disposed by this monitor.</remarks>
        public Ina3221(I2cDevice i2cDevice)
        {
            _i2cDevice = i2cDevice ?? throw new ArgumentNullException(nameof(i2cDevice));
        }

        /// <summary>
        /// Creates a monitor and owns the I2C device created from the settings.
        /// </summary>
        public Ina3221(I2cConnectionSettings settings)
            : this(CreateDevice(settings))
        {
            _disposeI2cDevice = true;
        }

        /// <summary>
        /// Selects power-down, triggered, or continuous voltage conversion.
        /// </summary>
        [Property]
        public Ina3221OperatingMode OperatingMode
        {
            get => (Ina3221OperatingMode)ReadConfiguration(0x0007, 0);
            set => WriteConfiguration(0x0007, 0, (int)value, nameof(value));
        }

        /// <summary>
        /// Selects which of the three channels participate in conversions.
        /// </summary>
        [Property]
        public Ina3221Channels EnabledChannels
        {
            get => (Ina3221Channels)ReadConfiguration(0x7000, 12);
            set => WriteConfiguration(0x7000, 12, (int)value, nameof(value));
        }

        /// <summary>
        /// Selects the number of samples averaged for each measurement.
        /// </summary>
        [Property]
        public Ina3221AveragingMode AveragingMode
        {
            get => (Ina3221AveragingMode)ReadConfiguration(0x0E00, 9);
            set => WriteConfiguration(0x0E00, 9, (int)value, nameof(value));
        }

        /// <summary>
        /// Selects the bus-voltage conversion time per channel and sample.
        /// </summary>
        [Property]
        public Ina3221ConversionTime BusVoltageConversionTime
        {
            get => (Ina3221ConversionTime)ReadConfiguration(0x01C0, 6);
            set => WriteConfiguration(0x01C0, 6, (int)value, nameof(value));
        }

        /// <summary>
        /// Selects the shunt-voltage conversion time per channel and sample.
        /// </summary>
        [Property]
        public Ina3221ConversionTime ShuntVoltageConversionTime
        {
            get => (Ina3221ConversionTime)ReadConfiguration(0x0038, 3);
            set => WriteConfiguration(0x0038, 3, (int)value, nameof(value));
        }

        /// <summary>
        /// Resets the device to continuous shunt and bus conversion on all channels.
        /// </summary>
        [Command]
        public void Reset()
        {
            WriteRegister(Ina3221Register.Configuration, 0x8000);

            // Allow the first default conversion cycle to finish (6 x 1.1 ms).
            Thread.Sleep(10);
        }

        /// <summary>
        /// Reads the last converted bus voltage for channel 1, 2, or 3.
        /// </summary>
        [Telemetry("BusVoltage")]
        public ElectricPotential ReadBusVoltage(int channel)
        {
            ValidateChannel(channel);
            var register = (Ina3221Register)((int)Ina3221Register.Channel1BusVoltage + (channel - 1) * 2);
            var raw = unchecked((short)ReadRegister(register));
            return ElectricPotential.FromVolts((raw >> 3) * 0.008);
        }

        /// <summary>
        /// Reads the last converted shunt voltage for channel 1, 2, or 3.
        /// </summary>
        [Telemetry("ShuntVoltage")]
        public ElectricPotential ReadShuntVoltage(int channel)
        {
            ValidateChannel(channel);
            var register = (Ina3221Register)((int)Ina3221Register.Channel1ShuntVoltage + (channel - 1) * 2);
            var raw = unchecked((short)ReadRegister(register));
            return ElectricPotential.FromVolts((raw >> 3) * 0.00004);
        }

        /// <summary>
        /// Calculates channel current using the shunt resistance in ohms.
        /// </summary>
        /// <remarks>The INA3221 has no current or calibration register.</remarks>
        [Telemetry("Current")]
        public ElectricCurrent ReadCurrent(int channel, double shuntResistance)
        {
            ValidateShuntResistance(shuntResistance);
            return ElectricCurrent.FromAmperes(ReadShuntVoltage(channel).Volts / shuntResistance);
        }

        /// <summary>
        /// Calculates channel load power using the shunt resistance in ohms.
        /// </summary>
        /// <remarks>Uses the last converted bus and shunt voltages, not a hardware power register.</remarks>
        [Telemetry("Power")]
        public Power ReadPower(int channel, double shuntResistance)
        {
            var current = ReadCurrent(channel, shuntResistance);
            return Power.FromWatts(ReadBusVoltage(channel).Volts * current.Amperes);
        }

        /// <summary>
        /// Releases the monitor and disposes its internally created I2C device, if any.
        /// </summary>
        public void Dispose()
        {
            if (_disposeI2cDevice)
            {
                _i2cDevice?.Dispose();
            }

            _i2cDevice = null;
        }

        internal static void ValidateChannel(int channel)
        {
            if (channel < 1 || channel > ChannelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(channel), "Channel must be 1, 2, or 3.");
            }
        }

        private static I2cDevice CreateDevice(I2cConnectionSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (settings.DeviceAddress < 0x40 || settings.DeviceAddress > 0x43)
            {
                throw new ArgumentOutOfRangeException(nameof(settings), "INA3221 addresses range from 0x40 to 0x43.");
            }

            return I2cDevice.Create(settings);
        }

        private static void ValidateShuntResistance(double shuntResistance)
        {
            if (shuntResistance <= 0 || double.IsNaN(shuntResistance) || double.IsInfinity(shuntResistance))
            {
                throw new ArgumentOutOfRangeException(nameof(shuntResistance), "Shunt resistance must be finite and positive, in ohms.");
            }
        }

        private int ReadConfiguration(ushort mask, int shift)
        {
            return (ReadRegister(Ina3221Register.Configuration) & mask) >> shift;
        }

        private void WriteConfiguration(ushort mask, int shift, int value, string parameterName)
        {
            if (value < 0 || value > (mask >> shift))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Invalid INA3221 configuration value.");
            }

            var configuration = ReadRegister(Ina3221Register.Configuration);
            WriteRegister(Ina3221Register.Configuration, (ushort)((configuration & ~mask) | (value << shift)));
        }

        private ushort ReadRegister(Ina3221Register register)
        {
            ThrowIfDisposed();
            SpanByte buffer = new byte[2];
            _i2cDevice.WriteRead(new byte[] { (byte)register }, buffer);
            return BinaryPrimitives.ReadUInt16BigEndian(buffer);
        }

        private void WriteRegister(Ina3221Register register, ushort value)
        {
            ThrowIfDisposed();
            SpanByte buffer = new byte[3];
            buffer[0] = (byte)register;
            BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(1, 2), value);
            _i2cDevice.Write(buffer);
        }

        private void ThrowIfDisposed()
        {
            if (_i2cDevice == null)
            {
                throw new ObjectDisposedException(nameof(Ina3221));
            }
        }
    }

    /// <summary>
    /// Operating-mode encodings in the INA3221 configuration register.
    /// </summary>
    public enum Ina3221OperatingMode
    {
        PowerDown = 0,
        ShuntVoltageTriggered = 1,
        BusVoltageTriggered = 2,
        ShuntAndBusTriggered = 3,
        AdcOff = 4,
        ShuntVoltageContinuous = 5,
        BusVoltageContinuous = 6,
        ShuntAndBusContinuous = 7
    }

    /// <summary>
    /// Channel-enable bits, combinable to select multiple channels.
    /// </summary>
    [Flags]
    public enum Ina3221Channels
    {
        None = 0,
        Channel1 = 4,
        Channel2 = 2,
        Channel3 = 1,
        All = Channel1 | Channel2 | Channel3
    }

    /// <summary>
    /// Sample-count encodings in the INA3221 configuration register.
    /// </summary>
    public enum Ina3221AveragingMode
    {
        Samples1 = 0,
        Samples4 = 1,
        Samples16 = 2,
        Samples64 = 3,
        Samples128 = 4,
        Samples256 = 5,
        Samples512 = 6,
        Samples1024 = 7
    }

    /// <summary>
    /// Conversion-time encodings shared by bus and shunt measurements.
    /// </summary>
    public enum Ina3221ConversionTime
    {
        Microseconds140 = 0,
        Microseconds204 = 1,
        Microseconds332 = 2,
        Microseconds588 = 3,
        Microseconds1100 = 4,
        Microseconds2116 = 5,
        Microseconds4156 = 6,
        Microseconds8244 = 7
    }

    internal enum Ina3221Register : byte
    {
        Configuration = 0x00,
        Channel1ShuntVoltage = 0x01,
        Channel1BusVoltage = 0x02,
        Channel2ShuntVoltage = 0x03,
        Channel2BusVoltage = 0x04,
        Channel3ShuntVoltage = 0x05,
        Channel3BusVoltage = 0x06
    }
}
