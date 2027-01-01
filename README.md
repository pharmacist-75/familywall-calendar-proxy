# FamilyWall Calendar Proxy

A lightweight calendar proxy that enhances FamilyWall's iCalendar feeds for integration with Home Assistant.

## Motivation

FamilyWall provides calendar subscriptions via iCalendar (ICS). However, Home Assistant's calendar integration does not expose event attendees.

FamilyWall Calendar Proxy aims to bridge this gap by processing the original calendar feed and providing enhanced, personalized calendar feeds without requiring a custom Home Assistant integration.

## Implemented Features

- Retrieve calendar events from FamilyWall's iCalendar feed
- Parse iCalendar data using Ical.Net
- Extract event attendees and organizers
- Preserve calendar event data, including recurrence rules
- Support secure configuration of the calendar source URL
- Validate configuration at application startup
- Handle HTTP and calendar parsing errors
- Support cancellation of calendar requests
- In-memory calendar caching with configurable refresh interval
- Thread-safe calendar refresh
- Fallback to the last successfully loaded calendar on refresh failures
- Configurable retry interval after failed refreshes
- Protection against modifications of cached calendar data
- Participant resolution based on iCalendar attendees and organizer
- Participant-based calendar filtering
- Case-insensitive participant matching
- Participant names appended to event titles in the combined family calendar
- Preservation of calendar metadata, time zone definitions and recurrence rules
- iCalendar serialization
- HTTP endpoints for combined and individual calendar feeds
- Centralized HTTP error handling
- Multi-stage Docker build with non-root execution
- Docker Compose deployment
- Automated Docker image publishing to GitHub Container Registry
- Support for AMD64 and ARM64 architectures

## Planned Features

- Integrate with Home Assistant through its native Remote Calendar integration.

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
- Docker
- GitHub Actions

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

### Cache configuration

The calendar cache uses the following default settings:

| Environment variable | Default | Description |
|---|---:|---|
| `FamilyWall__RefreshIntervalMinutes` | 15 | Calendar cache refresh interval in minutes. |
| `FamilyWall__RetryIntervalSeconds` | 60 | Retry interval after a failed calendar refresh in seconds. |

Both environment variables are optional and can be used to override the default settings in Docker deployments.

The calendar is refreshed on demand when the refresh interval has elapsed. If a refresh fails, the last successfully loaded calendar is served until the next refresh attempt succeeds.

Both configuration values must be greater than zero.

## Known limitations

- FamilyWall may omit participants without an assigned email address from the iCalendar export. Assigning an email address to each family member resolves this issue in the tested setup.
- Recurrence exceptions with different participant assignments are not explicitly handled.

## Participant assignment

Participants are determined using the following rules:

- If attendees are available, the event is assigned to all named attendees.
- If no valid attendee names are available, the organizer is used as a fallback.
- Events without participant information are only included in the combined family calendar.

The combined family calendar includes participant names in event titles, for example:

- Dentist [Lena]
- Kindergarten festival [Daniel, Emilia]

Events without assigned participants retain their original titles.

### Build and Test

```shell
dotnet build
dotnet test
```

### Run

```shell
dotnet run --project FamilyWallCalendarProxy
```

## Calendar Endpoints

| Endpoint | Description |
| --- | --- |
| `/calendar.ics` | Combined calendar with participant names appended to event titles |
| `/calendar/{participant}.ics` | Individual calendar with original event titles |

Participant names are matched case-insensitively.
Unknown participants receive a valid, empty calendar.

### HTTP Status Codes

| Status Code | Description |
| --- | --- |
| 200 | Calendar successfully returned, including cached fallback data |
| 502 | Invalid calendar data received from FamilyWall |
| 503 | FamilyWall unavailable or request timed out |
| 500 | Unexpected internal error |

## Docker Deployment

Prebuilt Docker images are published to the GitHub Container Registry:

`ghcr.io/pharmacist-75/familywall-calendar-proxy`

### Docker Compose

1. Copy `compose.example.yaml` to `compose.yaml`.
2. Copy `.env.example` to `.env`.
3. Set `FAMILYWALL_CALENDAR_URL` in `.env`.
4. Start the container:

   `docker compose up -d`

The calendar feeds are available at:

- `http://localhost:8080/calendar.ics`
- `http://localhost:8080/calendar/{participant}.ics`

By default, the container port is bound to localhost. Adjust the network configuration if access from another host or container is required.

### Image Tags

- `latest` – latest published version
- `0.5` – latest patch release of version 0.5
- `0.5.0` – specific release

Images are available for AMD64 and ARM64.

### Updating

`docker compose pull`

`docker compose up -d`

### Security

The FamilyWall calendar URL contains sensitive access information. Never commit the `.env` file to source control.

Calendar endpoints are unauthenticated and should only be accessible within a trusted private network.

## Privacy

The proxy is designed for self-hosted deployment. Calendar data is processed locally, and no additional external services are required.

FamilyWall calendar subscription URLs should be treated as confidential credentials.

## Project Status

The core calendar proxy functionality has been implemented and verified against an actual FamilyWall calendar feed.

Calendar caching, participant-based filtering, title enrichment and HTTP endpoints are fully implemented.

Docker deployment is supported.

Integration with Home Assistant is the next planned milestone.

## License

This project is licensed under the MIT License.
See the [LICENSE](LICENSE) file for details.

## Disclaimer

This is an independent project and is not affiliated with or endorsed by FamilyWall or Home Assistant.