[<- Back](../README.md)

# Commands

## Table of Contents

- [General Commands](#-general-commands)
- [Saphi Commands](#-saphi-commands)
- [Submission Feed](#-submission-feed)
- [Profile Commands](#-profile-commands)
- [Moderator Commands](#️-moderator-commands)

## 📋 General Commands

### `/help`
Lists all commands along with description and usage example.

**Usage:**
```
/help
```

**Response:**
- All commands with description, example and notes, nine per page in three columns, marked as Saphi, General or Team
- Buttons to navigate between pages

**Note:**
- Saphira sends the command help via DM and confirms it with a reply only you can see. When your DMs from server members are disabled, the help comes as that reply instead

### `/livestreams`
List all CTR livestreams from server members.

**Usage:**
```
/livestreams
```

**Response:**
- List of currently streaming members with their stream links
- Buttons to navigate between pages, 15 entries per page

**Requirements:**
- Bot needs "Server Members Intent" and "Presence Intent" enabled
- Only streams from users are detected whose Discord status is set to "Streaming"

### `/ping`
Check the bot's latency and uptime.

**Usage:**
```
/ping
```

**Response:**
- Bot latency in milliseconds
- Bot uptime

### `/server`
Get detailed information about the current server.

**Usage:**
```
/server
```

**Response:**
- General information (name, description, creation date, owner)
- Server statistics (members, emotes, roles, channels)
- Server limits (max bitrate, upload size, members)

## 🏁 Saphi Commands

All Saphi commands read from the Saphi REST API (v3 wherever an endpoint exists, v2 otherwise) and answer with a Components V2 card, or an embed where fields side by side read better (/achievements, /metrics, /track, /tracks, /paintjob, /paintjobs, /skin, /skins, /wheel, /wheels, /pbs, /ask, /help). Paged results have ◀ ▶ buttons, and where a result has several views (game modes, categories, ranking types, locked/unlocked) dropdowns below the result change the view without running the command again, each with an icon per option and the active one preselected. On most commands only the person who ran the command can use these controls; they expire after 10 minutes.

**Shared options**

Most commands accept the same optional filters. Leaving them off uses the same defaults as the website.

- `player` - Defaults to **you**: the Saphi player whose profile holds your Discord ID (see `/verify`). Autocomplete searches every player by username.
- `mode` - The game mode: Time Trial, Relic Race, Crystal Challenge or Ring Rally (default: Time Trial; on battle arenas, Crystal Challenge). Ring Rally scores are shown in points.
- `collection` - The track collection: Saphi Tracks, Community Tracks or Original Tracks (default: Saphi Tracks). Times are never compared across collections.
- `track` - Autocomplete lists every track of every collection, e.g. `Drive Thru Danger · Saphi Tracks`.

**Cooldown:** 15 seconds unless stated otherwise (team members exempt). Cooldowns, page sizes and how long the controls work are defaults that can be changed in the [configuration](./setup.md#configuration).

### `/ask`
Searches the website's wiki and installation guide for an answer.

**Usage:**
```
/ask question:<question or keywords>
```

**Response:**
- The question, then the best matching section: its title, where it is in the wiki, its text and a link to read on. Tables are shown as lists
- Links to up to two other sections that match about as well
- If the wiki has nothing on it, a note with a link to the wiki

### `/leaderboard`
The leaderboard of one track.

**Usage:**
```
/leaderboard track:<track> [mode:<mode>] [category:<category>]
```

**Response:**
- Track name linking to its page, author and type, then game mode, category, collection and player count one per line beside the track thumbnail
- Placement, player, time and standard tier per entry, 40 per page
- Dropdowns to switch between the game modes the track can be played in, and between Course and Lap

### `/track`
Everything about one track.

**Usage:**
```
/track track:<track>
```

**Response:**
- Title linking to the track page; author, type and collection below it
- The track thumbnail; details (laps, difficulty, CTR token, date added) and activity (submissions, players, rating) side by side
- The current record of every category of every mode the track can be played in
- Target times (relics as 🥇 Platinum, 🥈 Gold, 🥉 Sapphire, plus the crystal countdown) and the standard times per tier, one column per mode and category
- The latest timeline events (shortcut and tech discoveries)
- The track's banner at the bottom and "Track #123" in the footer

### `/sr-history`
How the site record of a track progressed over time.

**Usage:**
```
/sr-history track:<track> [mode:<mode>] [category:<category>]
```

**Response:**
- Game mode, category, record count, and the current record with since when it has stood, beside the track thumbnail; the title links to the track page
- A small card per record, two side by side, oldest first: time, holder, character and engine, improvement, date and the track version when records span several. Opens on the last page, where the current record (👑) comes last
- Timeline events as cards marked with 📌 between the records
- Dropdowns to switch game mode and category, 10 per page

### `/site-records`
The current record of every track.

**Usage:**
```
/site-records [mode:<mode>] [collection:<collection>] [engine:<engine>] [country:<country>]
```

**Response:**
- Game mode, collection, filters and record count at the top
- A small card per track, three side by side: time and standard tier, holder, character and engine, and when it was set. 15 per page
- Dropdowns to switch game mode, collection and category (all categories, or one of the categories the selected mode is timed in)
- With `engine` or `country`, the best times set with that engine or by players from that country

### `/pbs`
A player's personal best times.

**Usage:**
```
/pbs [player:<player>] [mode:<mode>] [collection:<collection>]
```

**Response:**
- A small card per PB, two side by side next to the avatar: track, time and standard tier, placement, character and engine, and when it was submitted. 10 per page
- Dropdowns to switch game mode, collection and category (all categories, or one of the categories the selected mode is timed in); `mode` and `collection` only pick what is shown first

### `/achievements`
A player's stats.

**Usage:**
```
/achievements [player:<player>] [mode:<mode>] [collection:<collection>]
```

**Response:**
- *Performance:* first places, podiums, points, course and lap points, total time
- *Averages:* average finish, average rank, average SR:PR
- *Activity:* completed tracks, submissions, first and last submission
- *Most Played:* track, character and engine
- Game mode and collection dropdowns below switch the stats; `mode` and `collection` only pick what is shown first. Anyone can use them, as the response is public

### `/standards`
Which standards a player has reached on each track.

**Usage:**
```
/standards [player:<player>] [collection:<collection>]
```

**Response:**
- Game mode, collection and track count beside the player's avatar
- A summary column per category: how many tracks reach each tier as their best, and how many reach none
- A small card per track, two side by side, with its best tier in every category. 12 per page
- Dropdown to switch between the collections that have standards

**Notes:**
- Without `collection`, Saphi Tracks are shown

### `/matchup`
Two players head to head on every track both have played.

**Usage:**
```
/matchup opponent:<player> [player:<player>] [mode:<mode>] [collection:<collection>]
```

**Response:**
- The score and who leads
- Every shared time grouped by who won it, closest battles first: the track, the winner's time vs the loser's time and the gap, 30 per page
- Dropdown to compare all categories, Course or Lap

**Notes:**
- Compares you against the opponent unless `player` is given

### `/rankings`
The player or country rankings.

**Usage:**
```
/rankings [type:<ranking>] [scope:<Players|Countries>] [mode:<mode>] [collection:<collection>] [category:<category>] [engine:<engine>] [country:<country>]
```

**Parameters:**
- `type` - Points, Average Finish, Average Rank, Total Time, SR:PR, Medal Table or Percentile (default: Points)
- `scope` - Rank players or countries (default: Players)

**Response:**
- Rank, player or country and the ranked value, 50 per page, loaded page by page
- For averages, how many of the tracks the player has covered when it is not all of them
- Dropdown to switch to another ranking type

### `/tracks`
The tracks of a collection.

**Usage:**
```
/tracks [collection:<collection>] [type:<track type>]
```

**Response:**
- A small card per track, three side by side: name, author, rating, submission count, track ID and type. 12 per page

**Cooldown:**
- 30 seconds (team members exempt)

### `/paintjob`
The details of a paintjob.

**Usage:**
```
/paintjob paintjob:<paintjob>
```

**Response:**
- Title linking to its page on the site, with the author below it
- The kart type it fits, and when it was added
- What unlocks it, and the characters that start with it
- Its thumbnail as a large image

### `/paintjobs`
The paintjobs players can apply on their karts.

**Usage:**
```
/paintjobs [kart:<kart type>]
```

**Response:**
- A small card per paintjob, three side by side, sorted by name: author, the kart type it fits, what unlocks it and the paintjob ID. 12 per page
- `kart` lists only the paintjobs that fit the kart or the hovercraft

### `/skin`
The details of a skin.

**Usage:**
```
/skin skin:<skin>
```

**Response:**
- Title linking to its page on the site, with the author below it
- The character it belongs to, and when it was added
- What unlocks it, and the characters that start with it
- Its thumbnail as a large image

### `/skins`
The skins players can apply on their characters.

**Usage:**
```
/skins [character:<character>]
```

**Response:**
- A small card per skin, three side by side, sorted by name: author, the character it belongs to, what unlocks it and the skin ID. 12 per page
- `character` lists only that character's skins

### `/wheel`
The details of a set of wheels.

**Usage:**
```
/wheel wheels:<wheels>
```

**Response:**
- Title linking to its page on the site, with the author below it
- The effect of each layer (surface, marks, impact), and when it was added
- What unlocks it, and the characters that start with it
- Its thumbnail as a large image

### `/wheels`
The wheels players can put on their karts.

**Usage:**
```
/wheels
```

**Response:**
- A small card per set of wheels, three side by side, sorted by name: author, their effects (e.g. ✨ Roll · Skidmarks), what unlocks them and the wheels ID. 12 per page

Autocomplete lists every paintjob with its kart type, every skin with its character and every set of wheels, by name. Cosmetics are free to use (🔓) or need an unlockable (🔒 with its unlock condition). Unlockables hidden on the site show as a secret unlock.

### `/events`
The timeline of discoveries and track changes.

**Usage:**
```
/events [track:<track>] [search:<text>]
```

**Response:**
- Date, name, type, track and description of each event, newest first, 12 per page

### `/unlockables`
The rewards a player has unlocked.

**Usage:**
```
/unlockables [player:<player>]
```

**Response:**
- How many unlockables are unlocked, overall and towards profile progress
- Unlocked items with their type and when they were unlocked
- Dropdown to show the locked items with their unlock condition, 30 per page

### `/metrics`
Race metrics recorded by the Saphi client.

**Usage:**
```
/metrics [player:<player>] [track:<track>] [mode:<mode>] [collection:<collection>]
```

**Response:**
- Totals (time spent, distance, boosts, jumps, drifts…), bests (longest airtime, highest speed…), averages and achievements
- Without `track`, totals are summed across the collection's tracks, bests show the track they were set on and averages are the mean of the per-track averages
- Defaults to Time Trial on Saphi Tracks (with `track`, its own collection), like every other command. When the player has no metrics there, the first mode or collection they have metrics in is shown
- Game mode and collection dropdowns below switch between the modes and collections the player has metrics in; `mode` and `collection` only pick what is shown first. Anyone can use them, as the response is public

## 📣 Submission Feed

Saphira posts every new submission to the channel configured as `channels.submission_feed`, checking once a minute by default. World records get a gold card; other submissions take the colour of the standard they reached. Each post lists the track, mode, category, time, standard reached, character, engine and country one per row beside the player's profile picture (Discord's default avatar if they have none), with the track's banner below and the submission ID and when it was submitted in the footer. World records are marked with 🏆, other submissions with 🏁. Time trial runs get a **Watch ghost** button below the card that opens the run in the site's ghost viewer.

## 👤 Profile Commands

### `/profile`
See your user profile.

**Usage:**
```
/profile
```

**Response:**
- Your Discord profile information

### `/toggle`
Toggle notification roles on or off.

**Usage:**
```
/toggle role:<role-name>
```

**Parameters:**
- `role` - The role to toggle (autocomplete available)

**Available Roles:**
- Saphi Updates
- Server Updates
- WR Feed
- CTE Updates

**Response:**
- Confirmation of role addition or removal

**Cooldown:**
- 15 seconds (team members exempt)

### `/verify`
Verify yourself by linking your Discord account to your Saphi profile.

**Usage:**
```
/verify
```

**How it works:**

Saphira guides you through the verification process automatically:

1. Run `/verify`
2. If your Discord ID is not yet linked to your Saphi profile, Saphira will show you instructions along with your Discord ID
3. Add your Discord ID to your user profile on the Saphi website
4. Run `/verify` again to automatically receive the "Verified" role

Once linked, Saphi commands default to your own profile when no player is given.

**Response:**
- If already verified: Notification that you are already verified
- If not linked: Verification instructions with your Discord ID displayed
- If linked: Automatic role assignment and confirmation

**Requirements:**
- Bot's role must be higher than "Verified" role in hierarchy
- Your Discord ID must be set in your Saphi user profile

## 🛡️ Moderator Commands

> **Note:** These commands require the "Saphi Team" role.

### `/clearcache`
Clear the bot's in-memory cache.

**Usage:**
```
/clearcache
```

**Features:**
- Clears cached API data (categories, tracks, characters)
- Forces fresh data to be fetched on next request
- Useful when API data has been updated

**Permissions Required:**
- Saphi Team role

### `/dm`
Send a direct message to a user as the bot.

**Usage:**
```
/dm message:<message-text> user:<@user>
```

**Parameters:**
- `message` - The message text to send
- `user` - The user to DM

**Common Failure Reasons:**
- User has DMs disabled from server members
- User has blocked the bot
- User's privacy settings prevent DMs

**Permissions Required:**
- Saphi Team role

### `/post`
Send a message to a specific channel as the bot.

**Usage:**
```
/post message:<message-text> channel:<#channel>
```

**Parameters:**
- `message` - The message text to send
- `channel` - The target channel

**Permissions Required:**
- Saphi Team role

### `/purge`
Delete the last X messages in the current channel.

**Usage:**
```
/purge count:<number>
```

**Parameters:**
- `count` - Number of messages to delete (1-100)

**Limitations:**
- Only deletes messages less than 14 days old (Discord limitation)
- Maximum 100 messages per command

**Permissions Required:**
- Saphi Team role

### `/react`
Add a reaction to any message as the bot.

**Usage:**
```
/react emote:<emoji> messageId:<message-id>
```

**Parameters:**
- `emote` - The emoji or custom emote to react with
- `messageId` - The ID of the message to react to

**How to get a Message ID:**
1. Enable Developer Mode in Discord Settings → Advanced
2. Right-click on a message
3. Click "Copy ID"

**Supported Emotes:**
- Unicode emojis (😀, ✅, ⭐, etc.)
- Custom server emotes (`<:name:id>`)

**Permissions Required:**
- Saphi Team role
