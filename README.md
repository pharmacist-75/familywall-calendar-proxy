# FamilyWall Calendar Proxy

A lightweight calendar proxy that enhances FamilyWall's iCalendar feeds for integration with Home Assistant.

## Motivation

FamilyWall provides calendar subscriptions via iCalendar (ICS). However, Home Assistant's calendar integration does not expose event attendees.

FamilyWall Calendar Proxy aims to bridge this gap by processing the original calendar feed and providing enhanced, personalized calendar feeds without requiring a custom Home Assistant integration.

## Implemented Features

- Retrieve calendar events from FamilyWall's iCalendar feed.
- Parse iCalendar data using Ical.Net.
- Extract event attendees and organizers.
- Preserve calendar event data, including recurrence rules.
- Support secure configuration of the calendar source URL.
- Validate configuration at application startup.
- Handle HTTP and calendar parsing errors.
- Support cancellation of calendar requests.

## Planned Features

- Provide individual calendar feeds for each family member.
- Provide a combined calendar with attendee names included in event titles.
- Cache calendar data to minimize requests to FamilyWall.
- Support configurable refresh intervals and family member mappings.
- Integrate with Home Assistant through its native Remote Calendar integration.
- Support self-hosted deployment using Docker.

## Architecture

```mermaid
flowchart TD
    FW[FamilyWall ICS Feed] --> Proxy[FamilyWall Calendar Proxy]
    Proxy --> Combined[Combined Calendar]
    Proxy --> Individual[Individual Calendars]
    Combined --> HA[Home Assistant]
    Individual --> HA
```

## Technology Stack

- C#
- .NET 10 LTS
- ASP.NET Core Minimal API
- Ical.Net
- NUnit
- NSubstitute
- Docker (planned)

## Local Development

### Prerequisites

- .NET 10 SDK
- A FamilyWall iCalendar subscription URL

### Configuration

The FamilyWall calendar URL must be configured before starting the application.

For local development, use .NET User Secrets:

```shell
dotnet user-secrets set "FamilyWall:CalendarUrl" "YOUR_ICAL_URL" --project FamilyWallCalendarProxy
```

Alternatively, provide the following environment variable:

```text
FamilyWall__CalendarUrl
```

The calendar URL must be a valid HTTPS URL.

Never commit the actual calendar URL to source control.

### Build and Test

```shell
dotnet build
dotnet test
```

### Run

```shell
dotnet run --project FamilyWallCalendarProxy
```

## Privacy

The proxy is designed for self-hosted deployment. Calendar data is processed locally, and no additional external services are required.

FamilyWall calendar subscription URLs should be treated as confidential credentials.

## Project Status

This project is currently in early development.

Calendar retrieval and parsing have been implemented and verified against an actual FamilyWall calendar feed.

Enhanced calendar feeds, caching and Home Assistant integration are not yet available.

## License

This project is licensed under the MIT License.
See the [LICENSE](LICENSE) file for details.

## Disclaimer

This is an independent project and is not affiliated with or endorsed by FamilyWall or Home Assistant.