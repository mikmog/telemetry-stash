using System.Device.Gpio;
using TelemetryStash.Peripherals.Display;

namespace SmartClothing.NfClient
{
    public class PowerbankDisplay
    {
        private Ssd1306Display _display;

        public PowerbankDisplay(GpioController gpioController)
        {
            GpioController = gpioController;
        }

        public GpioController GpioController { get; private set; }

        public void Initialize()
        {
            _display = new Ssd1306Display(GpioController);
        }

        public void DrawSplash()
        {
            // Draw the splash screen on the display
        }

        public void DrawHeatingLevel(short heatingLevel)
        {
            _display.DrawText(heatingLevel.ToString());
        }

        public void DrawBatteryPercentage(int percentage)
        {
            // Draw the battery percentage text on the display
        }

        public void DrawPowerUsage(int powerInWatt, int current, int batteryVoltage)
        {
            // Draw the power usage text on the display
        }
    }
}
