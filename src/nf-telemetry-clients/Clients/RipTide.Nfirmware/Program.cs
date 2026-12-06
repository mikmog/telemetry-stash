using System.Diagnostics;
using System.Threading;

namespace RipTide.Nfirmware
{
    public class Program
    {
        public static void Main()
        {
            Debug.WriteLine("Zzzz");
            Thread.Sleep(Timeout.Infinite);
        }
    }
}
