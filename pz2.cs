using System;
using System.Collections.Generic;
using System.Linq;

public abstract class Vehicle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public int Year { get; set; }
    public int Capacity { get; set; }
    public abstract string Display();
    public virtual decimal DailyCost(int km) => km * 0.4m;
}

public class Bus : Vehicle
{
    public bool HasWifi { get; set; }
    public override string Display() => $"Bus: {Name}, Year:{Year}, Seats:{Capacity}, Wifi:{HasWifi}";
    public override decimal DailyCost(int km) => base.DailyCost(km) + Capacity * 0.5m;
}

public class Taxi : Vehicle
{
    public decimal TariffPerKm { get; set; } = 1.0m;
    public override string Display() => $"Taxi: {Name}, Year:{Year}, Seats:{Capacity}, Tariff:{TariffPerKm:F2}/km";
    public override decimal DailyCost(int km) => Math.Max(20m, km * TariffPerKm);
}

public class Truck : Vehicle
{
    public double PayloadTons { get; set; }
    public override string Display() => $"Truck: {Name}, Year:{Year}, Seats:{Capacity}, Payload:{PayloadTons}t";
    public override decimal DailyCost(int km) => base.DailyCost(km) + (decimal)PayloadTons * 15m;
}

public static class Program
{
    public static void Main()
    {
        var vehicles = new List<Vehicle>
        {
            new Bus { Name="InterCity 300", Year=2018, Capacity=52, HasWifi=true },
            new Taxi { Name="Skoda Octavia", Year=2021, Capacity=4, TariffPerKm=1.05m },
            new Truck { Name="MAN TGX", Year=2016, Capacity=2, PayloadTons=12.5 },
            new Bus { Name="CityLine 110", Year=2019, Capacity=38, HasWifi=false }
        };

        int planKm = 120;

        foreach (var v in vehicles)
            Console.WriteLine($"{v.Display()} | Cost:{v.DailyCost(planKm):0.00}");

        var maxCap = vehicles.OrderByDescending(v => v.Capacity).First();
        Console.WriteLine($"Max capacity: {maxCap.Name} ({maxCap.Capacity})");

        var avgCost = vehicles.Average(v => v.DailyCost(planKm));
        Console.WriteLine($"Average cost for {planKm} km: {avgCost:0.00}");
    }
}
