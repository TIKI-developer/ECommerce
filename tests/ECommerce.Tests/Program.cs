namespace ECommerce.Tests
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var firstTest = new FirstTest();
            var secondTest = new SecondTest();
            var sixTest = new SixTest();
            var regressionTest = new RegressionTest();

            //regressionTest.Run();
            //firstTest.Run();
            //secondTest.Run();
            sixTest.Run();
        }
    }
}
