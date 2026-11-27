using System.CommandLine;
using TcpWtf.NumberSequence.Client;
using Unlimitedinf.Utilities;
using Unlimitedinf.Utilities.Extensions;

namespace TcpWtf.NumberSequence.Tool.Commands
{
    internal static class DaysSinceCommand
    {
        public static Command Create(Option<Stamp> stampOption, Option<Verbosity> verbosityOption)
        {
            Command rootCommand = new("days-since", "Create and manage days since alerts.");

            Argument<string> idArgument = new("daysSinceId") { Description = "The id of the days since." };
            Option<bool> rawOption = new("--raw") { Description = "Show raw json object(s) instead of the nicer summary format." };

            Command createCommand = new("create", "Create a new days since.")
            {
                stampOption,
                verbosityOption,
            };
            createCommand.AddCreateAliases();
            createCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    return HandleCreateAsync(stamp, verbosity);
                });
            rootCommand.Subcommands.Add(createCommand);

            Command updateCommand = new("update", "Update an existing days since.")
            {
                stampOption,
                verbosityOption,
                idArgument,
                rawOption,
            };
            updateCommand.AddUpdateAliases();
            updateCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    string id = parseResult.GetRequiredValue(idArgument);
                    bool raw = parseResult.GetValue(rawOption);
                    return HandleEditAsync(id, raw, stamp, verbosity);
                });
            rootCommand.Subcommands.Add(updateCommand);

            Command readCommand = new("read", "Read an existing days since.")
            {
                stampOption,
                verbosityOption,
                idArgument,
                rawOption,
            };
            readCommand.AddReadAliases();
            readCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    string id = parseResult.GetRequiredValue(idArgument);
                    bool raw = parseResult.GetValue(rawOption);
                    return HandleGetAsync(id, raw, stamp, verbosity);
                });
            rootCommand.Subcommands.Add(readCommand);

            Command listCommand = new("list", "Get existing days sinces.")
            {
                stampOption,
                verbosityOption,
            };
            listCommand.AddListAliases();
            listCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    return HandleListAsync(stamp, verbosity);
                });
            rootCommand.Subcommands.Add(listCommand);

            Command deleteCommand = new("delete", "Delete a days since with all of its events.")
            {
                stampOption,
                verbosityOption,
                idArgument,
            };
            deleteCommand.AddDeleteAliases();
            deleteCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    string id = parseResult.GetRequiredValue(idArgument);
                    return HandleDeleteAsync(id, stamp, verbosity);
                });
            rootCommand.Subcommands.Add(deleteCommand);


            Command eventCommand = new("event", "Create and manage days since events that reset the counter.");
            Argument<long> eventIdArgument = new("eventId") { Description = "The id of the event." };

            Command eventCreateCommand = new("create", "Create a new days since event.")
            {
                stampOption,
                verbosityOption,
                idArgument,
                rawOption,
            };
            eventCreateCommand.AddCreateAliases();
            eventCreateCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    string id = parseResult.GetRequiredValue(idArgument);
                    bool raw = parseResult.GetValue(rawOption);
                    return HandleEventCreateAsync(id, raw, stamp, verbosity);
                });

            Command eventUpdateCommand = new("update", "Update an existing days since event.")
            {
                stampOption,
                verbosityOption,
                idArgument,
                eventIdArgument,
                rawOption,
            };
            eventUpdateCommand.AddUpdateAliases();
            eventUpdateCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    string id = parseResult.GetRequiredValue(idArgument);
                    long eventId = parseResult.GetRequiredValue(eventIdArgument);
                    bool raw = parseResult.GetValue(rawOption);
                    return HandleEventEditAsync(id, eventId, raw, stamp, verbosity);
                });

            Command eventDeleteCommand = new("delete", "Delete a days since event, which moves the counter back to the latest remaining one.")
            {
                stampOption,
                verbosityOption,
                idArgument,
                eventIdArgument,
                rawOption,
            };
            eventDeleteCommand.AddDeleteAliases();
            eventDeleteCommand.SetAction(
                (parseResult, cancellationToken) =>
                {
                    Stamp stamp = parseResult.GetRequiredValue(stampOption);
                    Verbosity verbosity = parseResult.GetRequiredValue(verbosityOption);
                    string id = parseResult.GetRequiredValue(idArgument);
                    long eventId = parseResult.GetRequiredValue(eventIdArgument);
                    bool raw = parseResult.GetValue(rawOption);
                    return HandleEventDeleteAsync(id, eventId, raw, stamp, verbosity);
                });

            eventCommand.Subcommands.Add(eventCreateCommand);
            eventCommand.Subcommands.Add(eventUpdateCommand);
            eventCommand.Subcommands.Add(eventDeleteCommand);
            rootCommand.Subcommands.Add(eventCommand);


            return rootCommand;
        }

        private static async Task HandleCreateAsync(Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);

            Contracts.DaysSince daysSince = new()
            {
                AccountName = TokenProvider.GetAccount(),
                Id = Input.GetString(nameof(daysSince.Id), Guid.NewGuid().ToString().Split('-').Last()),
                FriendlyName = Input.GetString(nameof(daysSince.FriendlyName)),
                LastOccurrence = DateOnly.FromDateTime(DateTime.Now),
            };

            string answer = Input.GetString("Do you want to set Value, or the ValueLines? Default is Value, or enter any text to do ValueLines");
            if (answer == null)
            {
                daysSince.Value = Input.GetString(nameof(daysSince.Value));
            }
            else
            {
                daysSince.ValueLine1 = Input.GetString(nameof(daysSince.ValueLine1));
                daysSince.ValueLine2 = Input.GetString(nameof(daysSince.ValueLine2));
                daysSince.ValueLine3 = Input.GetString(nameof(daysSince.ValueLine3));
                daysSince.ValueLine4 = Input.GetString(nameof(daysSince.ValueLine4));
            }

            daysSince = await client.DaysSince.CreateAsync(daysSince);
            Console.WriteLine(daysSince.ToJsonString(indented: true));
        }

        private static async Task HandleEditAsync(string id, bool raw, Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);

            Contracts.DaysSince daysSince = await client.DaysSince.GetAsync(id);

            daysSince.FriendlyName = Input.GetString(nameof(daysSince.FriendlyName), daysSince.FriendlyName);

            string answer = Input.GetString("Do you want to update Value, or the ValueLines? Default is Value, or enter any text to do ValueLines");
            if (answer == null)
            {
                daysSince.Value = Input.GetString(nameof(daysSince.Value), daysSince.Value);
                daysSince.ValueLine1 = null;
                daysSince.ValueLine2 = null;
                daysSince.ValueLine3 = null;
                daysSince.ValueLine4 = null;
            }
            else
            {
                daysSince.Value = null;
                daysSince.ValueLine1 = Input.GetString(nameof(daysSince.ValueLine1), daysSince.ValueLine1);
                daysSince.ValueLine2 = Input.GetString(nameof(daysSince.ValueLine2), daysSince.ValueLine2);
                daysSince.ValueLine3 = Input.GetString(nameof(daysSince.ValueLine3), daysSince.ValueLine3);
                daysSince.ValueLine4 = Input.GetString(nameof(daysSince.ValueLine4), daysSince.ValueLine4);
            }

            daysSince = await client.DaysSince.UpdateAsync(daysSince);
            PrintDaysSince(daysSince, raw);
        }

        private static async Task HandleGetAsync(string id, bool raw, Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);
            Contracts.DaysSince daysSince = await client.DaysSince.GetAsync(id);
            PrintDaysSince(daysSince, raw);
        }

        private static async Task HandleListAsync(Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);
            List<Contracts.DaysSince> daysSinces = await client.DaysSince.ListAsync();

            PrintDaysSinces(daysSinces.ToArray());
        }

        private static async Task HandleDeleteAsync(string id, Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);

            Contracts.DaysSince daysSince = await client.DaysSince.GetAsync(id);
            if (!Input.GetBool($"Delete days since [{daysSince.Id}] with its {daysSince.Events.Count} events? This can't be undone"))
            {
                Console.WriteLine("Not deleted.");
                return;
            }

            await client.DaysSince.DeleteAsync(daysSince.Id);
            Console.WriteLine($"Deleted days since [{daysSince.Id}].");
        }

        private static async Task HandleEventCreateAsync(string id, bool raw, Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);
            Contracts.DaysSince daysSince = await client.DaysSince.GetAsync(id);
            PrintDaysSince(daysSince, raw);

            Contracts.DaysSinceEvent daysSinceEvent = new()
            {
                EventDate = Input.GetDateOnly(nameof(daysSinceEvent.EventDate), DateOnly.FromDateTime(DateTime.Now)),
                Description = Input.GetString(nameof(daysSinceEvent.Description)),
            };
            daysSince.Events.Add(daysSinceEvent);

            daysSince = await client.DaysSince.UpdateAsync(daysSince);
            PrintDaysSince(daysSince, raw);
        }

        private static async Task HandleEventEditAsync(string id, long eventId, bool raw, Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);

            Contracts.DaysSince daysSince = await client.DaysSince.GetAsync(id);
            Contracts.DaysSinceEvent daysSinceEvent = daysSince.Events.Single(x => x.Id == eventId);

            daysSinceEvent.EventDate = Input.GetDateOnly(nameof(daysSinceEvent.EventDate), DateOnly.FromDateTime(DateTime.Now));
            daysSinceEvent.Description = Input.GetString(nameof(daysSinceEvent.Description));

            daysSince = await client.DaysSince.UpdateAsync(daysSince);
            PrintDaysSince(daysSince, raw);
        }

        private static async Task HandleEventDeleteAsync(string id, long eventId, bool raw, Stamp stamp, Verbosity verbosity)
        {
            NsTcpWtfClient client = new(new Logger<NsTcpWtfClient>(verbosity), TokenProvider.GetAsync, stamp);

            Contracts.DaysSince daysSince = await client.DaysSince.GetAsync(id);
            Contracts.DaysSinceEvent daysSinceEvent = daysSince.Events.SingleOrDefault(x => x.Id == eventId);
            if (daysSinceEvent == default)
            {
                Console.WriteLine($"Event [{eventId}] not found on days since [{daysSince.Id}].");
                return;
            }

            if (!Input.GetBool($"Delete event [{daysSinceEvent.Id}] from {daysSinceEvent.EventDate:yyyy-MM-dd}, \"{daysSinceEvent.Description}\"? This can't be undone"))
            {
                Console.WriteLine("Not deleted.");
                return;
            }

            daysSince = await client.DaysSince.DeleteEventAsync(daysSince.Id, eventId);
            PrintDaysSince(daysSince, raw);
        }

        private static void PrintDaysSince(Contracts.DaysSince daysSince, bool raw)
        {
            if (raw)
            {
                Console.WriteLine(daysSince.ToJsonString(indented: true));
            }
            else
            {
                // When displaying a days since by default, nicely output the data instead of dumping the json out.
                // Primarily for days since with more events (as it reduces the amount of scrolling necessary).
                Console.WriteLine();

                Console.WriteLine("Summary:");
                PrintDaysSinces(daysSince);

                Console.WriteLine($"Events ({daysSince.Events.Count}):");
                Output.WriteTable(
                    daysSince.Events
                        .OrderByDescending(x => x.EventDate)
                        .ThenBy(x => x.Id)
                        .Select(x => new
                        {
                            x.Id,
                            x.EventDate,
                            AgoDays = DateOnly.FromDateTime(DateTime.Now).DayNumber - x.EventDate.DayNumber,
                            x.Description,
                        }),
                    nameof(Contracts.DaysSinceEvent.Id),
                    nameof(Contracts.DaysSinceEvent.EventDate),
                    "AgoDays",
                    nameof(Contracts.DaysSinceEvent.Description));
            }
        }

        private static void PrintDaysSinces(params Contracts.DaysSince[] daysSinces)
        {
            Output.WriteTable(
                daysSinces.Select(x => new
                {
                    x.Id,
                    x.FriendlyName,
                    x.Value,
                    x.LastOccurrence,
                    AgoDays = DateOnly.FromDateTime(DateTime.Now).DayNumber - x.LastOccurrence.DayNumber,
                    EventCount = x.Events.Count,
                }),
                nameof(Contracts.DaysSince.Id),
                nameof(Contracts.DaysSince.FriendlyName),
                nameof(Contracts.DaysSince.Value),
                nameof(Contracts.DaysSince.LastOccurrence),
                "AgoDays",
                "EventCount");
        }
    }
}
