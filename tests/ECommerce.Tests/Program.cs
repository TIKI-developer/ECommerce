namespace ECommerce.Tests
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var firstTest = new FirstTest();
            var secondTest = new SecondTest();
            var regressionTest = new RegressionTest();

            firstTest.Run();
            secondTest.Run();
            regressionTest.Run();
        }
    }
}
