using System.Collections;
using TelemetryStash.Inaxxx.Sensor;
using TelemetryStash.Shared;

namespace SmartClothing.NfClient
{
    public class AppSettings
    {
        public AppSettings() { }

        public AppSettings(ConfigurationReader reader)
        {
            var dictionary = reader.ReadConfiguration();
            Configure(dictionary);
        }

        private void Configure(IDictionary dictionary)
        {
            InaxxxSensor.Configure(dictionary);
        }

        public InaxxxSensorSettings InaxxxSensor { get; set; } = new();
    }
}
