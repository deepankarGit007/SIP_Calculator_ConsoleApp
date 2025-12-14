using System;
using System.ComponentModel;
using System.Globalization;
using System.Net.Http;
using System.Reflection.Metadata;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MyApp
{
    public class ZeroAndNegativeException : Exception
    {
        public ZeroAndNegativeException(string message) : base(message) { }
    }

    public class InvalidYearException : Exception
    {
        public InvalidYearException(string message) : base(message) { }
    }

    public class YearThresholdException : Exception
    {
        public YearThresholdException(string message) : base(message) { }
    }

    public class InflationData
    {
        public double Rate { get; set; }
        public string? Source { get; set; }
    }

    public class Program
    {
        private static readonly HttpClient httpClient = new HttpClient();

        public static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            double monthlySIP;
            int years;
            double annualRateOfReturn;
            double inflationRate = 0;
            bool useInflation = false;

            Console.WriteLine("---------------Welcome to SIP Calculator---------------");
        Comehere:
            while (true)
            {
                try
                {
                    Console.Write("\nEnter the monthly SIP amount (in INR) : ");
                    monthlySIP = Convert.ToDouble(Console.ReadLine());
                    try
                    {
                        if (monthlySIP < 0 || monthlySIP == 0)
                        {
                            throw new ZeroAndNegativeException("\nERROR : SIP amount cannot be 0 or negative.");
                        }
                    }
                    catch (ZeroAndNegativeException e)
                    {
                        Console.WriteLine(e.Message);
                        goto Comehere;
                    }

                Year:
                    Console.Write("Enter the number of years : ");
                    years = Convert.ToInt32(Console.ReadLine());
                    try
                    {
                        if (years < 0 || years == 0)
                        {
                            throw new InvalidYearException("\nERROR : Wrong year format. Please try again.\n");
                        }
                        else if (years > 30)
                        {
                            throw new YearThresholdException("\nERROR : Entered year should not be more than 30 year.");
                        }
                    }
                    catch (InvalidYearException e)
                    {
                        Console.WriteLine(e.Message);
                        goto Year;
                    }
                    catch (YearThresholdException e)
                    {
                        Console.WriteLine(e.Message);
                        goto Year;
                    }

                    Console.Write("Enter expected annual return rate (in %) : ");
                    annualRateOfReturn = Convert.ToDouble(Console.ReadLine());

                // Ask if user wants to include inflation adjustment
                InflationChoice:
                    Console.Write("\nDo you want to adjust for inflation? (Y/N) : ");
                    string? inflationChoice = Console.ReadLine()?.Trim().ToUpper();

                    if (inflationChoice == "Y")
                    {
                        useInflation = true;
                        Console.WriteLine("\nFetching current inflation rate from market data...");

                        var inflationData = await FetchInflationRate();

                        if (inflationData != null && inflationData.Rate > 0)
                        {
                            inflationRate = inflationData.Rate;
                            Console.WriteLine($"Current Inflation Rate: {inflationRate:F2}% (Source: {inflationData.Source})");
                        }
                        else
                        {
                            Console.WriteLine("\nUnable to fetch live inflation data. Using default rate.");
                            Console.Write("Enter inflation rate manually (in %) : ");
                            inflationRate = Convert.ToDouble(Console.ReadLine());
                        }
                    }
                    else if (inflationChoice == "N")
                    {
                        useInflation = false;
                    }
                    else
                    {
                        Console.WriteLine("\nInvalid choice. Please enter Y or N.");
                        goto InflationChoice;
                    }

                    break;

                }
                catch (Exception e)
                {
                    Console.WriteLine("\nERROR : " + e.Message);
                }
            }

            double monthlyRateOfReturn = annualRateOfReturn / 12 / 100;
            double monthlyInflationRate = useInflation ? (inflationRate / 12 / 100) : 0;

            int totalMonths = years * 12;

            // Calculate nominal maturity amount
            double maturityAmount = 0;
            for (int i = 0; i < totalMonths; i++)
            {
                maturityAmount += monthlySIP * Math.Pow(1 + monthlyRateOfReturn, totalMonths - i);
            }

            double totalInvestment = monthlySIP * totalMonths;
            double profit = maturityAmount - totalInvestment;

            // Calculate inflation-adjusted values
            double inflationAdjustedMaturity = 0;
            double realRateOfReturn = 0;

            if (useInflation)
            {
                // Discount the maturity amount by inflation
                inflationAdjustedMaturity = maturityAmount / Math.Pow(1 + monthlyInflationRate, totalMonths);

                // Calculate real rate of return
                realRateOfReturn = ((1 + annualRateOfReturn / 100) / (1 + inflationRate / 100) - 1) * 100;
            }

            CultureInfo indianCulture = new CultureInfo("hi-IN");

            Console.Write("\nCalculating");
            Thread.Sleep(750);
            Console.Write(".");
            Thread.Sleep(750);
            Console.Write(".");
            Thread.Sleep(750);
            Console.Write(".\n");
            Thread.Sleep(750);

            Console.WriteLine("\n=============== SIP Calculation Result ===============");
            Console.WriteLine($"\nInvestment Details:");
            Console.WriteLine($" • Monthly SIP: {monthlySIP.ToString("C", indianCulture)}");
            Console.WriteLine($" • Investment Period: {years} years ({totalMonths} months)");
            Console.WriteLine($" • Expected Annual Return: {annualRateOfReturn:F2}%");
            if (useInflation)
            {
                Console.WriteLine($" • Inflation Rate: {inflationRate:F2}%");
                Console.WriteLine($" • Real Rate of Return: {realRateOfReturn:F2}%");
            }

            Console.WriteLine($"\nNominal Values (Without Inflation Adjustment):");
            Console.WriteLine($" • Total Investment: {totalInvestment.ToString("C", indianCulture)}");
            Console.WriteLine($" • Maturity Amount: {maturityAmount.ToString("C", indianCulture)}");

            if (profit > 0)
            {
                Console.WriteLine($" • Profit Earned: {profit.ToString("C", indianCulture)}");
            }
            else if (profit < 0)
            {
                Console.WriteLine($" • Loss: {profit.ToString("C", indianCulture)}");
            }
            else
            {
                Console.WriteLine(" • BreakEven Hit");
            }

            if (useInflation)
            {
                double inflationAdjustedProfit = inflationAdjustedMaturity - totalInvestment;

                Console.WriteLine($"\nInflation-Adjusted Values (Real Purchasing Power):");
                Console.WriteLine($" • Inflation-Adjusted Maturity: {inflationAdjustedMaturity.ToString("C", indianCulture)}");

                if (inflationAdjustedProfit > 0)
                {
                    Console.WriteLine($" • Real Profit: {inflationAdjustedProfit.ToString("C", indianCulture)}");
                }
                else if (inflationAdjustedProfit < 0)
                {
                    Console.WriteLine($" • Real Loss: {inflationAdjustedProfit.ToString("C", indianCulture)}");
                }
                else
                {
                    Console.WriteLine(" • BreakEven Hit");
                }

                double purchasingPowerLoss = maturityAmount - inflationAdjustedMaturity;
                Console.WriteLine($" • Purchasing Power Erosion: {purchasingPowerLoss.ToString("C", indianCulture)}");
            }

            Console.WriteLine("\n======================================================");

            while (true)
            {
            Confirmation:
                Console.Write("\nPress (Y) if you want to do next calculation or (N) to Exit : ");
                string? confirmation = Console.ReadLine();
                if (confirmation == "n" || confirmation == "N")
                {
                    break;
                }
                else if (confirmation == "y" || confirmation == "Y")
                {
                    goto Comehere;
                }
                else if (confirmation == "")
                {
                    Console.WriteLine("\nNo Input Received. Please select the valid option (Y/N).");
                    goto Confirmation;
                }
                else
                {
                    Console.WriteLine("\nInvalid Entry. Please select the valid option (Y/N).");
                    goto Confirmation;
                }
            }

            Console.WriteLine("\nThank you for using the SIP Calculator!");
            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        private static async Task<InflationData> FetchInflationRate()
        {
            try
            {
                // Option 1: World Bank API for India's CPI inflation
                // This is free and doesn't require an API key
                string url = "https://api.worldbank.org/v2/country/IND/indicator/FP.CPI.TOTL.ZG?format=json&date=2024";

                httpClient.Timeout = TimeSpan.FromSeconds(5);
                var response = await httpClient.GetStringAsync(url);

                using (JsonDocument doc = JsonDocument.Parse(response))
                {
                    var root = doc.RootElement;
                    if (root.GetArrayLength() > 1)
                    {
                        var data = root[1];
                        if (data.GetArrayLength() > 0)
                        {
                            var latestData = data[0];
                            if (latestData.TryGetProperty("value", out JsonElement valueElement) &&
                                valueElement.ValueKind != JsonValueKind.Null)
                            {
                                double rate = valueElement.GetDouble();
                                return new InflationData
                                {
                                    Rate = rate,
                                    Source = "World Bank (Latest Available)"
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching inflation data: {ex.Message}");
            }

            return null;
        }
    }
}