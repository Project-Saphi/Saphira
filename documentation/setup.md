[<- Back](../README.md)

# Setup

## Table of Contents

- [System](#system)
- [Discord Application](#discord-application)
- [Configuration](#configuration)
- [Roles](#roles)
- [Permissions](#permissions)

## System

- .NET 9.0 or higher is required to run Saphira

## Discord Application

The bot application should be configured to have:

- The `Presence` Intent
- The `Server Members` Intent
- The `Message Content` Intent

These settings have to be configured in the Discord [Developer Portal](https://discord.com/developers/).

## Configuration

A `config.json` file needs to be created under `src/Saphira`. Copy `src/Saphira/config.example.json`, which lists every setting with its default value, and fill in at least the bot token, the server and the Saphi API:

```json
{
  "discord": {
    "bot_token": "",
    "bot_owner_id": 0,
    "guild_id": 0
  },
  "channels": {
    "commands_allowed": ["time-trials", "bot-spam"]
  },
  "roles": {
    "toggleable": ["Saphi Updates", "Server Updates", "WR Feed", "CTE Updates"]
  },
  "saphi_api": {
    "base_url": "",
    "api_key": ""
  }
}
```

Keys are lowercase snake_case. Every setting left out keeps its default, so `config.json` only needs what differs. Lists are the exception: they have no defaults. Durations are written as `hh:mm:ss`, e.g. `"00:00:15"` for 15 seconds. Saphira checks the configuration at startup and names every unknown key and invalid setting, such as `saphi_api.cache_durations.track`, before it stops.

| Setting | Default | Description |
|---------|---------|-------------|
| `discord.bot_token` | | The bot token from the Discord Developer Portal |
| `discord.bot_owner_id` | `0` | The ID of the Discord user who owns Saphira |
| `discord.guild_id` | `0` | The ID of the server Saphira runs on |
| `logging.minimum_level` | `Info` | The least severe messages still logged: `Critical`, `Error`, `Warning`, `Info`, `Verbose` or `Debug` (Discord.NET's `LogSeverity`) |
| `channels.main` | `general` | Where Saphira celebrates member milestones |
| `channels.dm_log` | `saphira-dms` | Where Saphira logs the DMs it receives |
| `channels.submission_feed` | `submissions` | Where Saphira posts the newest submissions |
| `channels.livestreams` | `livestreams` | Where Saphira posts livestreams and suppresses embeds of all messages |
| `channels.bot_trap` | | Anyone but the team who posts here is banned (see [Bot Trap](./features.md#bot-trap)); empty turns the trap off |
| `channels.commands_allowed` | | The channels where members may use commands; the team may use them anywhere |
| `roles.team` | `Saphi Team` | Members with this role may use team commands, have no cooldowns and are not moderated |
| `roles.verified` | `Verified` | Given by `/verify` |
| `roles.streaming` | `Streaming` | Given to members while they stream CTR |
| `roles.toggleable` | | The roles members may give and take themselves with `/toggle` |
| `bot_trap.delete_message_days` | `1` | How many days of messages the bot trap deletes with a ban, from 0 to 7 |
| `members.new_user_period` | `12:00:00` | How long after joining members count as new; new members that aren't verified may not post media |
| `members.milestone_step` | `100` | Every member count divisible by this is celebrated |
| `commands.default_cooldown` | `00:00:15` | The cooldown of commands with a cooldown that don't set their own |
| `commands.per_command` | | `cooldown` and `entries_per_page` of single commands, by command name, e.g. `"tracks": { "cooldown": "00:00:30" }`. A command keeps the defaults of what it leaves out |
| `autocomplete.max_suggestions` | `15` | How many suggestions are shown while typing a command option (at most 25) |
| `pagination.timeout` | `00:10:00` | How long the page buttons of a result keep working |
| `submission_feed.interval` | `00:01:00` | How often new submissions are posted |
| `submission_feed.look_back` | `10m` | How far back each run looks, in the Saphi API's format |
| `submission_feed.max_attempts` | `2` | How often a submission may fail to post before it is skipped |
| `saphi_api.base_url` | | The URL of the leaderboard website's API; must be `https` |
| `saphi_api.api_key` | | The key for the leaderboard website's API |
| `saphi_api.timeout` | `00:00:30` | How long a request may take |
| `saphi_api.cache_durations` | | How long the API's answers are cached, by kind of data; see `config.example.json` |

## Roles

Saphira needs a number of different roles to work properly. These are the default names; they can be changed in the `roles` section of the configuration:

- `Saphi Team` - This role needs to exist on the server and be given to team members or else access to moderator commands is unavailable
- `Server Updates` - This role can be toggled on by users to receive pings regarding server updates
- `Saphi Updates` - This role can be toggled on by users to receive pings regarding Saphi updates
- `Streaming` - This role is assigned to players who are streaming Crash Team Racing and have their Discord presence set to `Streaming`
- `Verified` - This role is for verified users so that channel visibility can be restricted to users with that role
- `WR Feed` - This role can be toggled on by users to receive pings when new world records are posted in the submission feed
- `CTE Updates` - This role can be toggled on by users to receive pings regarding Crash Team Editor updates

## Permissions

Saphira requires the following Discord bot permissions to function properly:

- **Manage Messages** - Required for the `/purge` command and the message policies to delete messages
- **Ban Members** - Required for the [bot trap](./features.md#bot-trap). Saphira's role must be above the roles of the members it should ban
- **Manage Roles** - Required for the `/verify` and `/toggle` commands to assign roles to users
- **Add Reactions** - Required for the `/react` command to add reactions to messages
- **Send Messages** - Required for posting messages via `/post` command and general bot responses
- **Embed Links** - Required for sending rich embed responses
- **Read Message History** - Required for various command functionalities

Make sure to grant these permissions when inviting the bot to your server, or assign them to the bot's role in your server settings.
