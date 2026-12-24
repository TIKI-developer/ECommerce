namespace ECommerce.Tests
{
    internal class Program
    {
        static void Main(string[] args)
        {
            FirstScenario firstScenario = new FirstScenario();
            SecondScenario secondScenario = new SecondScenario();
            firstScenario.Run();
            secondScenario.Run();
            new ThirdScenario().Run();
            new FourthScenario().Run();
            new FifthScenario().Run();
        }
    }
}
