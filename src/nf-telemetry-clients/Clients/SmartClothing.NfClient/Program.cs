using nanoFramework.Hardware.Esp32;
using System;
using System.Device.Gpio;
using System.Device.Pwm;
using System.Diagnostics;
using System.Threading;
using TelemetryStash.Inaxxx.Sensor;
using TelemetryStash.IO.Peripherals;

namespace SmartClothing.NfClient
{
    public class Program
    {
        public static void Main()
        {
            Debug.WriteLine("Starting...");
            Thread.Sleep(1000);
            UseCeramicAntenna();

            var display = new PowerbankDisplay(new GpioController());
            display.Initialize();
            display.DrawSplash();

            var powerController = new PowerController();
            var button = new Button(buttonPin: 0, display.GpioController);
            var ina3221 = new Ina3221Sensor(new InaxxxSensorSettings { DataPin = 22, ClockPin = 23 }, TimeSpan.FromSeconds(1), new string[0]);

            powerController.HeatingLevelChanged += (heatingLevel) =>
            {
                display.DrawHeatingLevel(heatingLevel);
            };

            button.OnButtonDown(() => powerController.SetNextHeatingLevel());


            //ina3221.DataReceived += (e) =>
            //{
            //    display.DrawText($"{e.Registers[0].Value}V {e.Registers[1].Value}A {e.Registers[2].Value}W");
            //};

            //ina3221.Start();
            //RunPwm();

            Debug.WriteLine("Zzzzz");
            Thread.Sleep(Timeout.Infinite);
        }

        public static void RunPwm()
        {
            Configuration.SetPinFunction(19, DeviceFunction.PWM1);
            var pwm = PwmChannel.CreateFromPin(19, frequency: 20_000);

            pwm.Start();
            Debug.WriteLine("PWM started");

            for (var j = 0; j < 10; j++)
            {
                Debug.WriteLine($"");
                Debug.WriteLine($"Iteration {j}");
                pwm.DutyCycle = 0.0;

                for (double i = 0; i <= 1; i += 0.01)
                {
                    pwm.DutyCycle = i;
                    Debug.WriteLine($"Duty cycle: {pwm.DutyCycle}. Freq: {pwm.Frequency} Hz");
                    Thread.Sleep(1000);
                }
            }

            pwm.Stop();
            pwm.Dispose();
        }

        public static void UseCeramicAntenna()
        {
            // https://wiki.seeedstudio.com/xiao_esp32c6_getting_started/
            // ESP32C6 enable ceramic antenna

            var gpio = new GpioController();

            gpio.OpenPin(3, PinMode.Output);
            gpio.Write(3, PinValue.Low); // Activate RF switch control

            Thread.Sleep(100);

            gpio.OpenPin(14, PinMode.Output);
            gpio.Write(14, PinValue.High); // Use external antenna
        }
    }
}
