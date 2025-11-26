using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public abstract class Vehicle : ICloneable, IComparable<Vehicle>
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public int Year { get; set; }
    public int Capacity { get; set; }

    public abstract decimal DailyCost(int km);

    public virtual object Clone()
    {
        return MemberwiseClone();
    }

    public int CompareTo(Vehicle other)
    {
        if (other == null) return 1;
        int byCapacity = Capacity.CompareTo(other.Capacity);
        if (byCapacity != 0) return byCapacity;
        return Year.CompareTo(other.Year);
    }

    public override string ToString()
    {
        return $"{GetType().Name} {Name} ({Year}), вмістимість {Capacity}";
    }
}

public class Bus : Vehicle
{
    public bool HasWifi { get; set; }

    public override decimal DailyCost(int km)
    {
        return km * 0.5m + Capacity * 0.2m;
    }
}

public class Taxi : Vehicle
{
    public bool IsPremium { get; set; }

    public override decimal DailyCost(int km)
    {
        return km * (IsPremium ? 1.2m : 0.8m);
    }
}

public class Truck : Vehicle
{
    public int MaxLoadKg { get; set; }

    public override decimal DailyCost(int km)
    {
        return km * 0.7m + MaxLoadKg * 0.001m;
    }
}

public class Fleet : IEnumerable<Vehicle>
{
    private readonly List<Vehicle> _vehicles = new();

    public void Add(Vehicle vehicle)
    {
        _vehicles.Add(vehicle);
    }

    public IEnumerator<Vehicle> GetEnumerator()
    {
        return _vehicles.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public IEnumerable<Vehicle> WithMinCapacity(int minCapacity)
    {
        foreach (var v in _vehicles)
            if (v.Capacity >= minCapacity)
                yield return v;
    }

    public IEnumerable<Bus> WifiBuses()
    {
        foreach (var v in _vehicles)
            if (v is Bus b && b.HasWifi)
                yield return b;
    }
}

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;

        var fleet = new Fleet();

        fleet.Add(new Bus { Name = "Міський", Year = 2018, Capacity = 50, HasWifi = true });
        fleet.Add(new Bus { Name = "Шкільний", Year = 2012, Capacity = 40, HasWifi = false });
        fleet.Add(new Taxi { Name = "Седан А", Year = 2020, Capacity = 4, IsPremium = false });
        fleet.Add(new Taxi { Name = "Преміум Х", Year = 2021, Capacity = 4, IsPremium = true });
        fleet.Add(new Truck { Name = "Вантаж 1", Year = 2017, Capacity = 2, MaxLoadKg = 5000 });
        fleet.Add(new Truck { Name = "Вантаж 2", Year = 2015, Capacity = 3, MaxLoadKg = 8000 });

        Console.WriteLine("Усі транспортні засоби:");
        foreach (var v in fleet)
            Console.WriteLine(v);

        Console.WriteLine();
        Console.WriteLine("Кастомний ітератор: вмістимість від 40 і більше:");
        foreach (var v in fleet.WithMinCapacity(40))
            Console.WriteLine(v);

        Console.WriteLine();
        Console.WriteLine("Кастомний ітератор: автобуси з Wi-Fi:");
        foreach (var b in fleet.WifiBuses())
            Console.WriteLine(b);

        Console.WriteLine();
        Console.WriteLine("Сортування (вмістимість → рік):");
        var sorted = fleet.OrderBy(v => v);
        foreach (var v in sorted)
            Console.WriteLine(v);

        Console.WriteLine();
        Console.WriteLine("LINQ: транспорт з 2018 року і новіший:");
        var recent = fleet.Where(v => v.Year >= 2018);
        foreach (var v in recent)
            Console.WriteLine(v);

        Console.WriteLine();
        Console.WriteLine("LINQ: групування за типом:");
        var grouped = fleet.GroupBy(v => v.GetType().Name);
        foreach (var group in grouped)
        {
            Console.WriteLine(group.Key);
            foreach (var v in group)
                Console.WriteLine("  " + v);
        }

        Console.WriteLine();
        int planKm = 120;
        var averageCost = fleet.Average(v => v.DailyCost(planKm));
        var maxCapacity = fleet.Max(v => v.Capacity);
        var totalBuses = fleet.Count(v => v is Bus);
        var premiumTaxis = fleet.Where(v => v is Taxi t && t.IsPremium).ToList();

        Console.WriteLine($"Середня вартість поїздки на {planKm} км: {averageCost:0.00}");
        Console.WriteLine($"Максимальна вмістимість: {maxCapacity}");
        Console.WriteLine($"Кількість автобусів: {totalBuses}");
        Console.WriteLine($"Преміум таксі: {premiumTaxis.Count}");

        Console.WriteLine();
        Console.WriteLine("Приклад клонування:");
        var original = new Bus { Name = "Міжміський", Year = 2019, Capacity = 45, HasWifi = true };
        var clone = (Bus)original.Clone();
        clone.Name = "Міжміський (копія)";

        Console.WriteLine(original);
        Console.WriteLine(clone);
    }
}
