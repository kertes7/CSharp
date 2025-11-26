using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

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

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;

        var vehicles = new List<Vehicle>
        {
            new Bus { Name = "Міський", Year = 2018, Capacity = 50, HasWifi = true },
            new Bus { Name = "Шкільний", Year = 2012, Capacity = 40, HasWifi = false },
            new Taxi { Name = "Седан А", Year = 2020, Capacity = 4, IsPremium = false },
            new Taxi { Name = "Преміум Х", Year = 2021, Capacity = 4, IsPremium = true },
            new Truck { Name = "Вантаж 1", Year = 2017, Capacity = 2, MaxLoadKg = 5000 },
            new Truck { Name = "Вантаж 2", Year = 2015, Capacity = 3, MaxLoadKg = 8000 }
        };

        Console.WriteLine("Початок роботи багатопоточної обробки");
        Console.WriteLine();

        var mutex = new Mutex();
        var log = new List<string>();
        int planKm = 150;

        Task t1 = Task.Run(() =>
        {
            decimal totalCost = 0;
            foreach (var v in vehicles)
                totalCost += v.DailyCost(planKm);

            mutex.WaitOne();
            log.Add($"Загальна вартість поїздок на {planKm} км: {totalCost:0.00}");
            mutex.ReleaseMutex();
        });

        Task t2 = Task.Run(() =>
        {
            int totalCapacity = 0;
            foreach (var v in vehicles)
                totalCapacity += v.Capacity;

            mutex.WaitOne();
            log.Add($"Загальна вмістимість усього автопарку: {totalCapacity}");
            mutex.ReleaseMutex();
        });

        Task t3 = Task.Run(() =>
        {
            int wifiBuses = 0;
            foreach (var v in vehicles)
                if (v is Bus b && b.HasWifi)
                    wifiBuses++;

            mutex.WaitOne();
            log.Add($"Кількість автобусів з Wi-Fi: {wifiBuses}");
            mutex.ReleaseMutex();
        });

        Task.WaitAll(t1, t2, t3);

        Console.WriteLine("Результати паралельних обчислень:");
        foreach (var line in log)
            Console.WriteLine(line);

        Console.WriteLine();
        Console.WriteLine("Порядок виводу може змінюватися, оскільки завдання виконуються паралельно");
    }
}
