using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public enum TripState
{
    Очікує,
    ВДорозі,
    Призупинена,
    Завершена,
    Скасована
}

public class Trip
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Route { get; set; } = "";
    public TripState State { get; private set; } = TripState.Очікує;
    public string VehicleName { get; set; } = "";

    public async Task StartAsync()
    {
        if (State != TripState.Очікує)
            throw new InvalidOperationException("Маршрут можна розпочати лише зі стану 'Очікує'");
        Console.WriteLine($"Запуск рейсу {Route} для транспорту {VehicleName}");
        await Task.Delay(500);
        State = TripState.ВДорозі;
        Console.WriteLine($"Стан рейсу {Route}: {State}");
    }

    public async Task PauseAsync()
    {
        if (State != TripState.ВДорозі)
            throw new InvalidOperationException("Призупинити можна лише рейс у стані 'В дорозі'");
        Console.WriteLine($"Призупинення рейсу {Route}");
        await Task.Delay(300);
        State = TripState.Призупинена;
        Console.WriteLine($"Стан рейсу {Route}: {State}");
    }

    public async Task ResumeAsync()
    {
        if (State != TripState.Призупинена)
            throw new InvalidOperationException("Відновити можна лише призупинений рейс");
        Console.WriteLine($"Відновлення рейсу {Route}");
        await Task.Delay(300);
        State = TripState.ВДорозі;
        Console.WriteLine($"Стан рейсу {Route}: {State}");
    }

    public async Task CompleteAsync()
    {
        if (State != TripState.ВДорозі && State != TripState.Призупинена)
            throw new InvalidOperationException("Завершити можна лише активний або призупинений рейс");
        Console.WriteLine($"Завершення рейсу {Route}");
        await Task.Delay(400);
        State = TripState.Завершена;
        Console.WriteLine($"Стан рейсу {Route}: {State}");
    }

    public async Task CancelAsync(string reason)
    {
        if (State == TripState.Завершена)
            throw new InvalidOperationException("Неможливо скасувати вже завершений рейс");
        if (State == TripState.Скасована)
            throw new InvalidOperationException("Рейс вже скасований");
        Console.WriteLine($"Скасування рейсу {Route}. Причина: {reason}");
        await Task.Delay(300);
        State = TripState.Скасована;
        Console.WriteLine($"Стан рейсу {Route}: {State}");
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
        var trips = new List<Trip>
        {
            new Trip { Route = "Маршрут 1: Центр → Вокзал", VehicleName = "Автобус А1" },
            new Trip { Route = "Маршрут 2: Вокзал → Аеропорт", VehicleName = "Автобус А2" },
            new Trip { Route = "Маршрут 3: Центр → Мікрорайон", VehicleName = "Автобус А3" }
        };

        Console.WriteLine("Початкові стани рейсів:");
        foreach (var trip in trips)
            Console.WriteLine($"{trip.Route} — {trip.State}");

        Console.WriteLine();
        Console.WriteLine("Послідовність переходів станів для першого рейсу:");
        var first = trips[0];
        await first.StartAsync();
        await first.PauseAsync();
        await first.ResumeAsync();
        await first.CompleteAsync();

        Console.WriteLine();
        Console.WriteLine("Спроба скасувати завершений рейс:");
        try
        {
            await first.CancelAsync("Користувач передумав");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }

        Console.WriteLine();
        Console.WriteLine("Асинхронне керування станами інших рейсів з можливістю скасування:");

        var cts = new CancellationTokenSource();
        CancellationToken token = cts.Token;

        var controlTask = Task.Run(async () =>
        {
            try
            {
                await ManageTripAsync(trips[1], token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine($"Керування рейсом '{trips[1].Route}' було скасовано");
            }
        }, token);

        var controlTask2 = Task.Run(async () =>
        {
            try
            {
                await ManageTripAsync(trips[2], token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine($"Керування рейсом '{trips[2].Route}' було скасовано");
            }
        }, token);

        Task cancelInput = Task.Run(() =>
        {
            Console.WriteLine("Натисніть будь-яку клавішу, щоб скасувати керування рейсами");
            Console.ReadKey(true);
            cts.Cancel();
        });

        try
        {
            await Task.WhenAll(controlTask, controlTask2, cancelInput);
        }
        catch (OperationCanceledException)
        {
        }

        Console.WriteLine();
        Console.WriteLine("Кінцеві стани рейсів:");
        foreach (var trip in trips)
            Console.WriteLine($"{trip.Route} — {trip.State}");
    }

    private static async Task ManageTripAsync(Trip trip, CancellationToken token)
    {
        Console.WriteLine($"Початок керування рейсом: {trip.Route}");
        token.ThrowIfCancellationRequested();
        await trip.StartAsync();
        token.ThrowIfCancellationRequested();
        await Task.Delay(500, token);
        await trip.CompleteAsync();
    }
}
