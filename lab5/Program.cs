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

        RunAsync().GetAwaiter().GetResult();
    }

    private static async Task RunAsync()
    {
        var vehicles = new List<Vehicle>
        {
            new Bus { Name = "Міський", Year = 2018, Capacity = 50, HasWifi = true },
            new Bus { Name = "Шкільний", Year = 2012, Capacity = 40, HasWifi = false },
            new Taxi { Name = "Седан А", Year = 2020, Capacity = 4, IsPremium = false },
            new Taxi { Name = "Преміум Х", Year = 2021, Capacity = 4, IsPremium = true },
            new Truck { Name = "Вантаж 1", Year = 2017, Capacity = 2, MaxLoadKg = 5000 },
            new Truck { Name = "Вантаж 2", Year = 2015, Capacity = 3, MaxLoadKg = 8000 }
        };

        var cts = new CancellationTokenSource();
        CancellationToken token = cts.Token;

        Console.WriteLine("Початок асинхронної обробки");
        Console.WriteLine("Натисніть будь-яку клавішу, щоб скасувати виконання завдань");
        var cancelTask = Task.Run(() =>
        {
            Console.ReadKey(true);
            cts.Cancel();
        });

        Task<decimal> totalCostTask = CalculateTotalCostAsync(vehicles, 200, token);
        Task<int> countNewVehiclesTask = CountNewVehiclesAsync(vehicles, 2018, token);
        Task<List<Vehicle>> premiumTaxiTask = GetPremiumTaxisAsync(vehicles, token);

        Task[] allTasks = { totalCostTask, countNewVehiclesTask, premiumTaxiTask, cancelTask };

        try
        {
            await Task.WhenAll(allTasks);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine();
            Console.WriteLine("Виконання однієї або кількох операцій було скасовано");
        }

        Console.WriteLine();

        if (totalCostTask.IsCompletedSuccessfully)
            Console.WriteLine($"Загальна вартість поїздок на 200 км: {totalCostTask.Result:0.00}");
        else
            Console.WriteLine("Обчислення загальної вартості було перервано");

        if (countNewVehiclesTask.IsCompletedSuccessfully)
            Console.WriteLine($"Кількість транспортних засобів з 2018 року: {countNewVehiclesTask.Result}");
        else
            Console.WriteLine("Підрахунок нових транспортних засобів було перервано");

        if (premiumTaxiTask.IsCompletedSuccessfully)
            Console.WriteLine($"Кількість преміум таксі: {premiumTaxiTask.Result.Count}");
        else
            Console.WriteLine("Вибірку преміум таксі було перервано");
    }

    private static async Task<decimal> CalculateTotalCostAsync(List<Vehicle> vehicles, int km, CancellationToken token)
    {
        decimal total = 0;
        foreach (var v in vehicles)
        {
            token.ThrowIfCancellationRequested();
            await Task.Delay(300, token);
            total += v.DailyCost(km);
        }
        return total;
    }

    private static async Task<int> CountNewVehiclesAsync(List<Vehicle> vehicles, int fromYear, CancellationToken token)
    {
        int count = 0;
        foreach (var v in vehicles)
        {
            token.ThrowIfCancellationRequested();
            await Task.Delay(200, token);
            if (v.Year >= fromYear)
                count++;
        }
        return count;
    }

    private static async Task<List<Vehicle>> GetPremiumTaxisAsync(List<Vehicle> vehicles, CancellationToken token)
    {
        var result = new List<Vehicle>();
        foreach (var v in vehicles)
        {
            token.ThrowIfCancellationRequested();
            await Task.Delay(250, token);
            if (v is Taxi t && t.IsPremium)
                result.Add(t);
        }
        return result;
    }
}
