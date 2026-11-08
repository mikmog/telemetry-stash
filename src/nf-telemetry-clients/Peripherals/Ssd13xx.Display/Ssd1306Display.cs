using Iot.Device.Ssd13xx;
using nanoFramework.Hardware.Esp32;
using System;
using System.Device.Gpio;
using System.Device.I2c;

namespace TelemetryStash.Peripherals.Display
{
    /// <summary>
    /// 128x32 display
    /// </summary>
    public class Ssd1306Display : IDisposable
    {
        private Ssd1306 _screen;

        public Ssd1306Display(GpioController gpioController)
        {
            Configuration.SetPinFunction(22, DeviceFunction.I2C1_DATA);
            Configuration.SetPinFunction(23, DeviceFunction.I2C1_CLOCK);

            _screen = new Ssd1306(
                i2cDevice: I2cDevice.Create(
                    new I2cConnectionSettings(
                        1,
                        Ssd1306.DefaultI2cAddress,
                        I2cBusSpeed.FastMode)),

                res: Ssd13xx.DisplayResolution.OLED128x32,
                gpio: gpioController,
                shouldDispose: false)
            {
                Font = new Sinclair8x8(),
                Orientation = DisplayOrientation.Landscape180
            };

            _screen.ClearScreen();
            _screen.Display();
        }

        public void DrawText(string text, int x = 0, int y = 5)
        {
            //text = $"{text}".PadRight(110);
            _screen.DrawString(x, y, text, size: 1);
            //_screen.Display();

            // https://docs.nanoframework.net/devicesdetails/Ssd13xx/README.html
            var buffer = new byte[] {   // 'cyote', 23x32px
0xff, 0xff, 0xff, 0xff, 0x8f, 0x87, 0x83, 0xd1, 0xf9, 0x07, 0x1f, 0xff, 0x01, 0x01, 0x0f, 0x7f,
0x3f, 0x9f, 0xef, 0x0f, 0x1f, 0x3f, 0x7f, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff,
0xff, 0xfc, 0x00, 0x00, 0x00, 0xf8, 0xff, 0xff, 0xff, 0xff, 0xfe, 0xfe, 0xfe, 0xfe, 0xff, 0xbf,
0x3f, 0x2f, 0x0f, 0xbf, 0x9f, 0xdf, 0xaf, 0x27, 0x32, 0x10, 0x00, 0x10, 0x13, 0x97, 0xd7, 0xf7,
0x97, 0xc3, 0xc7, 0xcb, 0xff, 0xfd, 0xfd, 0xfc, 0xfe, 0xfc, 0xff, 0xff, 0xff, 0xff, 0xff, 0x8f,
0xe3, 0xf8, 0xf8, 0xc3, 0x8f, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff };
            var width = 23;
            var height = 32;
            _screen.DrawDirectAligned(0, 0, width, height, buffer);

            _screen.DrawHorizontalLine(0, 3, 128, inverted: true);
            _screen.DrawVerticalLine(96, 0, 32, inverted: true);
            _screen.Display();
        }

        public void Dispose()
        {
        }

        private byte[] GetTextBytes(IFont Font, string text)
        {
            if (Font.Width == 8)
            {
                byte[] array = new byte[text.Length * Font.Height * Font.Width / 8];
                for (int i = 0; i < text.Length; i++)
                {
                    byte[] array2 = Font[text[i]];
                    for (int j = 0; j < Font.Height; j++)
                    {
                        array[i + j * text.Length] = (byte)((j < array2.Length) ? array2[j] : 0);
                    }
                }

                return array;
            }

            throw new Exception("Font width must be 8");
        }
    }
}
