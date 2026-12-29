# FamilyWall Calendar Proxy

A lightweight calendar proxy that enhances FamilyWall's iCalendar feeds for integration with Home Assistant.

## Motivation

FamilyWall provides calendar subscriptions via iCalendar (ICS). However, Home Assistant's calendar integration does not expose event attendees.

FamilyWall Calendar Proxy aims to bridge this gap by processing the original calendar feed and providing enhanced, personalized calendar feeds without requiring a custom Home Assistant integration.

## Planned Features

- Retrieve calendar events from FamilyWall's iCalendar feed.
- Extract event attendees and organizers.
- Provide individual calendar feeds for each family member.
- Provide a combined calendar with attendee names included in event titles.
- Preserve event details, recurrence rules and time zones.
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
- Docker

## Privacy

The proxy is designed for self-hosted deployment. Calendar data is processed locally, and no additional external services are required.

## Project Status

This project is currently in early development.

Installation, configuration and usage instructions will be added as the implementation progresses.

## License

This project is licensed under the MIT License.
See the [LICENSE](LICENSE) file for details.

## Disclaimer

This is an independent project and is not affiliated with or endorsed by FamilyWall or Home Assistant.