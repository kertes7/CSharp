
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

public class VehicleEventArgs : EventArgs
{
    public Vehicle Vehicle { get; }
    public string Action { get; }
    public VehicleEventArgs(Vehicle v, string action) { Vehicle = v; Action = action; }
}

public class QuoteEventArgs : EventArgs
{
    public Vehicle Vehicle { get; }
    public int Km { get; }
    public int Passengers { get; }
    public double CargoTons { get; }
    public decimal? Price { get; set; }
    public Exception Error { get; set; }
    public QuoteEventArgs(Vehicle v, int km, int passengers, double cargo) { Vehicle = v; Km = km; Passengers = passengers; CargoTons = cargo; }
}

public delegate string InfoFormatter(Vehicle v);
public delegate bool VehiclePredicate(Vehicle v);
public delegate decimal VehicleAggregator(Vehicle v);

public class Fleet
{
    private readonly List<Vehicle> _items = new();
    public event EventHandler<VehicleEventArgs> VehicleAdded;
    public event EventHandler<VehicleEventArgs> VehicleRemoved;
    public event EventHandler<VehicleEventArgs> VehicleUpdated;
    public event EventHandler<QuoteEventArgs> QuoteRequested;
    public event EventHandler<QuoteEventArgs> QuoteProcessed;

    public void Add(Vehicle v)
    {
        _items.Add(v);
        RaiseSafe(VehicleAdded, new VehicleEventArgs(v, "Add"));
    }

    public bool Remove(Guid id)
    {
        var v = _items.FirstOrDefault(x => x.Id == id);
        if (v == null) return false;
        _items.Remove(v);
        RaiseSafe(VehicleRemoved, new VehicleEventArgs(v, "Remove"));
        return true;
    }

    public bool UpdateCapacity(Guid id, int newCapacity)
    {
        var v = _items.FirstOrDefault(x => x.Id == id);
        if (v == null) return false;
        var old = v.Capacity;
        v.Capacity = newCapacity;
        RaiseSafe(VehicleUpdated, new VehicleEventArgs(v, $"Capacity {old}->{newCapacity}"));
        return true;
    }

    public IEnumerable<Vehicle> All() => _items.AsReadOnly();
    public IEnumerable<Vehicle> Filter(VehiclePredicate predicate)
    {
        foreach (var v in _items) if (predicate(v)) yield return v;
    }
    public void Print(InfoFormatter formatter)
    {
        foreach (var v in _items) Console.WriteLine(formatter(v));
    }
    public decimal Sum(VehicleAggregator aggregator)
    {
        decimal s = 0m; foreach (var v in _items) s += aggregator(v); return s;
    }

    public decimal TryQuote(Vehicle v, int km, int passengers, double cargo)
    {
        var args = new QuoteEventArgs(v, km, passengers, cargo);
        RaiseSafe(QuoteRequested, args);
        try
        {
            var price = v.QuoteTrip(km, passengers, cargo);
            args.Price = price;
            RaiseSafe(QuoteProcessed, args);
            return price;
        }
        catch (Exception ex)
        {
            args.Error = ex;
            RaiseSafe(QuoteProcessed, args);
            return 0m;
        }
    }

    private void RaiseSafe<T>(EventHandler<T> ev, T args) where T : EventArgs
    {
        var handler = ev;
        if (handler == null) return;
        foreach (Delegate d in handler.GetInvocationList())
        {
            try { ((EventHandler<T>)d)(this, args); }
            catch (Exception e) { Console.WriteLine($"Handler error: {e.Message}"); }
        }
    }
}

public class ConsoleLogger
{
    private readonly InfoFormatter _fmt;
    public ConsoleLogger(Fleet f, InfoFormatter fmt)
    {
        _fmt = fmt;
        f.VehicleAdded += OnAdded;
        f.VehicleRemoved += OnRemoved;
        f.VehicleUpdated += OnUpdated;
        f.QuoteRequested += OnQuoteReq;
        f.QuoteProcessed += OnQuoteDone;
    }
    void OnAdded(object s, VehicleEventArgs e) => Console.WriteLine($"[ADD] {_fmt(e.Vehicle)}");
    void OnRemoved(object s, VehicleEventArgs e) => Console.WriteLine($"[REM] {_fmt(e.Vehicle)}");
    void OnUpdated(object s, VehicleEventArgs e) => Console.WriteLine($"[UPD] {e.Action} :: {_fmt(e.Vehicle)}");
    void OnQuoteReq(object s, QuoteEventArgs e) => Console.WriteLine($"[QREQ] {_fmt(e.Vehicle)} km:{e.Km} pax:{e.Passengers} cargo:{e.CargoTons}");
    void OnQuoteDone(object s, QuoteEventArgs e)
    {
        if (e.Error != null) Console.WriteLine($"[QERR] {_fmt(e.Vehicle)} :: {e.Error.Message}");
        else Console.WriteLine($"[QOK] {_fmt(e.Vehicle)} price:{e.Price:0.00}");
    }
}

public class StatsCollector
{
    public int Added { get; private set; }
    public int Removed { get; private set; }
    public int Updated { get; private set; }
    public int QuotesOk { get; private set; }
    public int QuotesErr { get; private set; }

    public StatsCollector(Fleet f)
    {
        f.VehicleAdded += (_, __) => Added++;
        f.VehicleRemoved += (_, __) => Removed++;
        f.VehicleUpdated += (_, __) => Updated++;
        f.QuoteProcessed += (_, e) => { if (e.Error == null) QuotesOk++; else QuotesErr++; };
    }
}

public class FaultySubscriber
{
    public FaultySubscriber(Fleet f)
    {
        f.VehicleAdded += (_, e) => { if (e.Vehicle.Name.Contains("Fault")) throw new InvalidOperationException("Bad vehicle"); };
        f.QuoteProcessed += (_, e) => { if (e.Price.HasValue && e.Price.Value > 1000m) throw new Exception("Too expensive"); };
    }
}

public static class Program
{
    public static void Main()
    {
        var fleet = new Fleet();

        InfoFormatter fullInfo = v => v.Display() + $" | Cost(120):{v.DailyCost(120):0.00}";
        var logger = new ConsoleLogger(fleet, fullInfo);
        var stats = new StatsCollector(fleet);
        var faulty = new FaultySubscriber(fleet);

        var v1 = new Bus { Name = "InterCity 300", Year = 2018, Capacity = 52, HasWifi = true };
        var v2 = new Taxi { Name = "Skoda Octavia", Year = 2021, Capacity = 4, TariffPerKm = 1.05m };
        var v3 = new Truck { Name = "MAN TGX", Year = 2016, Capacity = 2, PayloadTons = 12.5 };
        var v4 = new Bus { Name = "CityLine 110", Year = 2019, Capacity = 38, HasWifi = false };
        var v5 = new Taxi { Name = "Fault Taxi", Year = 2023, Capacity = 3, TariffPerKm = 2.5m };

        fleet.Add(v1);
        fleet.Add(v2);
        fleet.Add(v3);
        fleet.Add(v4);
        fleet.Add(v5);

        fleet.UpdateCapacity(v4.Id, 40);
        fleet.Remove(v2.Id);

        VehiclePredicate isRecent = v => v.Year >= 2019;
        VehicleAggregator costSelector = v => v.DailyCost(150);
        fleet.Print(v => $"{v.Name} [{v.GetType().Name}]");
        Console.WriteLine($"Sum cost(150): {fleet.Sum(costSelector):0.00}");
        var recent = fleet.Filter(isRecent).ToList();
        foreach (var r in recent) Console.WriteLine($"Recent: {r.Display()}");

        Console.WriteLine($"Quote v1: {fleet.TryQuote(v1, 120, 50, 0):0.00}");
        Console.WriteLine($"Quote v3 ok: {fleet.TryQuote(v3, 200, 2, 8):0.00}");
        Console.WriteLine($"Quote v3 bad cargo: {fleet.TryQuote(v3, 100, 2, 50):0.00}");
        Console.WriteLine($"Quote v4 bad km: {fleet.TryQuote(v4, -10, 10, 0):0.00}");
        Console.WriteLine($"Quote v5 pricey: {fleet.TryQuote(v5, 600, 3, 0):0.00}");

        Console.WriteLine($"Stats -> add:{stats.Added} rem:{stats.Removed} upd:{stats.Updated} qOK:{stats.QuotesOk} qERR:{stats.QuotesErr}");
    }
}
