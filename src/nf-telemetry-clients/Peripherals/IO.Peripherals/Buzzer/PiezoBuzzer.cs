using nanoFramework.Hardware.Esp32;
using System;
using System.Device.Pwm;
using System.Threading;
using TelemetryStash.Shared;

namespace TelemetryStash.IO.Peripherals.Buzzer
{
    // Wiring 5V active buzzer
    // https://www.sunrom.com/p/electromagnetic-active-buzzer-5v

    public class PiezoBuzzer
    {
        private Thread _buzzerRunner;
        private PwmChannel _pwmChannel = null;

        private readonly ConcurrentQueue _tones = new();

        public void Initialize(PiezoBuzzerSettings settings)
        {
            Configuration.SetPinFunction(settings.Pin, settings.DeviceFunction);
            _pwmChannel = PwmChannel.CreateFromPin(settings.Pin);
            _pwmChannel.Stop();

            _buzzerRunner = new Thread(BuzzerRunner);
            _buzzerRunner.Start();
        }

        public void BuzzAsync(int frequency, TimeSpan duration)
        {
            _tones.Enqueue(new Tone(frequency, duration));
        }

        private void Buzz(int frequency, TimeSpan duration)
        {
            _pwmChannel.Frequency = frequency;
            _pwmChannel.Start();
            Thread.Sleep(duration);
            _pwmChannel.Stop();
        }

        private void BuzzerRunner()
        {
            while (true)
            {
                while (_tones.Count > 0)
                {
                    var tone = (Tone)_tones.Dequeue();
                    Buzz(tone.Frequency, tone.Duration);
                }

                Thread.Sleep(100);
            }
        }

        private class Tone
        {
            public Tone(int frequency, TimeSpan duration)
            {
                Frequency = frequency;
                Duration = duration;
            }

            public int Frequency { get; set; }
            public TimeSpan Duration { get; set; }
        }
    }
}
