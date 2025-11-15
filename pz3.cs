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

public delegate string InfoFormatter(Vehicle v);
public delegate bool VehiclePredicate(Vehicle v);
public delegate decimal VehicleAggregator(Vehicle v);

public static class FleetOps
{
    public static void Print(IEnumerable<Vehicle> items, InfoFormatter formatter)
    {
        foreach (var v in items) Console.WriteLine(formatter(v));
    }

    public static IEnumerable<Vehicle> Filter(IEnumerable<Vehicle> items, VehiclePredicate predicate)
    {
        foreach (var v in items) if (predicate(v)) yield return v;
    }

    public static decimal Sum(IEnumerable<Vehicle> items, VehicleAggregator aggregator)
    {
        decimal sum = 0m;
        foreach (var v in items) sum += aggregator(v);
        return sum;
    }

    public static int CountWhere(IEnumerable<Vehicle> items, VehiclePredicate predicate)
    {
        int c = 0;
        foreach (var v in items) if (predicate(v)) c++;
        return c;
    }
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

        InfoFormatter fullInfo = v => v.Display() + $" | Cost:{v.DailyCost(planKm):0.00}";
        InfoFormatter compactInfo = v => $"{v.Name} [{v.GetType().Name}]";
        VehiclePredicate isOverCap40 = v => v.Capacity > 40;
        VehiclePredicate hasWifiBus = v => v is Bus b && b.HasWifi;
        VehiclePredicate isRecent = v => v.Year >= 2019;
        VehicleAggregator costSelector = v => v.DailyCost(planKm);
        VehicleAggregator capacitySelector = v => v.Capacity;

        FleetOps.Print(vehicles, fullInfo);
        Console.WriteLine();

        var recent = FleetOps.Filter(vehicles, isRecent);
        FleetOps.Print(recent, compactInfo);
        Console.WriteLine();

        var wifiBuses = FleetOps.Filter(vehicles, hasWifiBus);
        FleetOps.Print(wifiBuses, fullInfo);
        Console.WriteLine();

        decimal totalCost = FleetOps.Sum(vehicles, costSelector);
        decimal totalCapOver40 = FleetOps.Sum(FleetOps.Filter(vehicles, isOverCap40), capacitySelector);
        int countWifi = FleetOps.CountWhere(vehicles, hasWifiBus);

        Console.WriteLine($"Total cost for {planKm} km: {totalCost:0.00}");
        Console.WriteLine($"Total capacity (cap>40): {totalCapOver40}");
        Console.WriteLine($"Wifi buses: {countWifi}");
    }
}
