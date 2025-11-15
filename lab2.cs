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
    public virtual void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name)) throw new ArgumentException("Name");
        if (Year < 1980 || Year > DateTime.UtcNow.Year + 1) throw new ArgumentOutOfRangeException(nameof(Year));
        if (Capacity < 0) throw new ArgumentOutOfRangeException(nameof(Capacity));
    }
    public virtual void Load(int passengers, double cargoTons)
    {
        if (passengers < 0 || cargoTons < 0) throw new ArgumentOutOfRangeException();
        if (passengers > Capacity) throw new InvalidOperationException("Passengers exceed capacity");
        if (cargoTons > 0) throw new NotSupportedException("Cargo not supported");
    }
    public virtual decimal QuoteTrip(int km, int passengers, double cargoTons)
    {
        if (km <= 0) throw new ArgumentOutOfRangeException(nameof(km));
        Validate();
        Load(passengers, cargoTons);
        return DailyCost(km);
    }
}

public class Bus : Vehicle
{
    public bool HasWifi { get; set; }
    public override string Display() => $"Bus: {Name}, {Year}, seats:{Capacity}, wifi:{HasWifi}";
    public override decimal DailyCost(int km) => base.DailyCost(km) + Capacity * 0.5m;
    public override void Load(int passengers, double cargoTons)
    {
        base.Load(passengers, cargoTons);
        if (cargoTons > 0) throw new NotSupportedException("Bus cargo not supported");
    }
    public override decimal QuoteTrip(int km, int passengers, double cargoTons)
    {
        var baseCost = base.QuoteTrip(km, passengers, cargoTons);
        return baseCost + (HasWifi ? 10m : 0m);
    }
}

public class Taxi : Vehicle
{
    public decimal TariffPerKm { get; set; } = 1.0m;
    public override string Display() => $"Taxi: {Name}, {Year}, seats:{Capacity}, {TariffPerKm:F2}/km";
    public override decimal DailyCost(int km) => Math.Max(20m, km * TariffPerKm);
    public override void Load(int passengers, double cargoTons)
    {
        base.Load(passengers, cargoTons);
        if (cargoTons > 0) throw new NotSupportedException("Taxi cargo not supported");
    }
}

public class Truck : Vehicle
{
    public double PayloadTons { get; set; }
    public override string Display() => $"Truck: {Name}, {Year}, seats:{Capacity}, payload:{PayloadTons}t";
    public override decimal DailyCost(int km) => base.DailyCost(km) + (decimal)PayloadTons * 15m;
    public override void Load(int passengers, double cargoTons)
    {
        if (passengers < 0 || cargoTons < 0) throw new ArgumentOutOfRangeException();
        if (passengers > Capacity) throw new InvalidOperationException("Passengers exceed capacity");
        if (cargoTons > PayloadTons) throw new InvalidOperationException("Cargo exceeds payload");
    }
}

public class ElectricBus : Bus
{
    public double BatteryKWh { get; set; }
    public double ConsumptionKWhPer100Km { get; set; } = 120;
    public decimal EnergyPricePerKWh { get; set; } = 0.15m;
    public override string Display() => $"E-Bus: {Name}, {Year}, seats:{Capacity}, wifi:{HasWifi}, {BatteryKWh}kWh";
    public override decimal DailyCost(int km)
    {
        var energy = (decimal)(km * (ConsumptionKWhPer100Km / 100.0));
        return Math.Max(15m, energy * EnergyPricePerKWh) + Capacity * 0.3m;
    }
}

public class RefrigeratedTruck : Truck
{
    public bool CoolingOn { get; set; }
    public double TargetTempC { get; set; } = 4.0;
    public override string Display() => $"FrigoTruck: {Name}, {Year}, seats:{Capacity}, payload:{PayloadTons}t, cold:{CoolingOn}@{TargetTempC}C";
    public override decimal DailyCost(int km)
    {
        var baseCost = base.DailyCost(km);
        return baseCost + (CoolingOn ? km * 0.2m : 0m);
    }
    public override void Load(int passengers, double cargoTons)
    {
        base.Load(passengers, cargoTons);
        if (CoolingOn && TargetTempC > 10) throw new InvalidOperationException("Cooling temp too high for refrigeration");
    }
}

public class LuxuryTaxi : Taxi
{
    public int ClassRating { get; set; } = 5;
    public bool FreeWater { get; set; } = true;
    public override string Display() => $"LuxTaxi: {Name}, {Year}, seats:{Capacity}, class:{ClassRating}";
    public override decimal DailyCost(int km) => base.DailyCost(km) * 1.3m + (FreeWater ? 0m : 2m);
}

public static class Program
{
    static decimal TryQuote(Vehicle v, int km, int passengers, double cargo)
    {
        try { return v.QuoteTrip(km, passengers, cargo); }
        catch (Exception ex) { Console.WriteLine($"Error [{v.Display()}]: {ex.Message}"); return 0m; }
    }

    public static void Main()
    {
        var fleet = new List<Vehicle>
        {
            new Bus { Name="InterCity 300", Year=2018, Capacity=52, HasWifi=true },
            new Taxi { Name="Skoda Octavia", Year=2021, Capacity=4, TariffPerKm=1.05m },
            new Truck { Name="MAN TGX", Year=2016, Capacity=2, PayloadTons=12.5 },
            new ElectricBus { Name="E-CityLine", Year=2022, Capacity=40, HasWifi=true, BatteryKWh=350, ConsumptionKWhPer100Km=110, EnergyPricePerKWh=0.18m },
            new RefrigeratedTruck { Name="Volvo FH Frigo", Year=2019, Capacity=2, PayloadTons=10, CoolingOn=true, TargetTempC=4 },
            new LuxuryTaxi { Name="BMW 7", Year=2023, Capacity=3, TariffPerKm=1.6m, ClassRating=5, FreeWater=true }
        };

        int km = 120;

        foreach (var v in fleet)
            Console.WriteLine($"{v.Display()} | Quote:{TryQuote(v, km, Math.Min(v.Capacity, Math.Max(1, v.Capacity-1)), v is Truck ? (v is RefrigeratedTruck ? 8.0 : 5.0) : 0):0.00}");

        Console.WriteLine($"Max capacity: {fleet.OrderByDescending(v => v.Capacity).First().Name}");
        Console.WriteLine($"Average quote: {fleet.Select(v => TryQuote(v, km, Math.Min(v.Capacity, 3), v is Truck ? 2 : 0)).Average():0.00}");

        TryQuote(fleet.OfType<Bus>().First(), km, 30, 1);
        TryQuote(fleet.OfType<Truck>().First(), km, 2, 50);
        TryQuote(fleet.OfType<Taxi>().First(), -10, 2, 0);
        var bad = new RefrigeratedTruck { Name="Bad Frigo", Year=2020, Capacity=2, PayloadTons=5, CoolingOn=true, TargetTempC=15 };
        TryQuote(bad, 50, 2, 3);
    }
}
