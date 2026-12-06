using nanoFramework.Hardware.Esp32;
using System.Collections;
using TelemetryStash.Shared;

namespace TelemetryStash.Ds18b20Sensor
{
    public class Ds18b20SensorSettings
    {
        private const string RxPinKey = "Ds18b20Sensor.RxPin";
        private const string RxComPortKey = "Ds18b20Sensor.RxComPort";

        private const string TxPinKey = "Ds18b20Sensor.TxPin";
        private const string TxComPortKey = "Ds18b20Sensor.TxComPort";

        public void Configure(IDictionary dictionary)
        {
            RxPin = dictionary.Int32(RxPinKey);
            RxComPort = dictionary.DeviceFunction(RxComPortKey);

            TxPin = dictionary.Int32(TxPinKey);
            TxComPort = dictionary.DeviceFunction(TxComPortKey);
        }

        public int RxPin { get; set; }
        public DeviceFunction RxComPort { get; set; }


        public int TxPin { get; set; }

        public DeviceFunction TxComPort { get; set; }
    }
}
