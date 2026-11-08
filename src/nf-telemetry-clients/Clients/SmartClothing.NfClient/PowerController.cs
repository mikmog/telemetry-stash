namespace SmartClothing.NfClient
{
    public class PowerController
    {
        public short HeatingLevel { get; private set; } = 0;

        public void SetNextHeatingLevel()
        {
            HeatingLevel += 20;
            if (HeatingLevel > 100)
            {
                HeatingLevel = 0;
            }

            HeatingLevelChanged?.Invoke(HeatingLevel);
        }

        public event HeatingLevelChangedEventHandler HeatingLevelChanged;


        public delegate void HeatingLevelChangedEventHandler(short newHeatingLevel);
    }
}
