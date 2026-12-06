[<- Back](../README.md)

# Features

Saphira has a bunch of built-in features that cannot be directly controlled via commands or settings. This document provides an overview about those features, along with conditions under which they are triggered.

## Table of Contents

- [DM Logging](#dm-logging)
- [Submission Feed](#submission-feed)
- [Livestreams](#livestreams)
- [Invite Link Blocker](#invite-link-blocker)
- [Restricted Content for new Members](#restricted-content-for-new-members)
- [Bot Trap](#bot-trap)
- [Member Count Celebration](#member-count-celebration)

## DM Logging

Saphira can log messages that it receives via DM into a configurable channel. This is useful for a number of things such as building a private player reporting system.

The log message contains the content of the message and the user information (such as the global name and the user ID). In combination with the `/dm` command, this can be used to communicate with users anonymously via Saphira.

## Submission Feed

Every minute, Saphira will automatically post the newest submissions to a dedicated channel (`SubmissionFeedChannel`). Each submission is a card with the track, mode, category, time, standard reached, character, engine and country, the player's profile picture (or a default avatar in a colour picked by their player ID) and the track's banner, with the submission ID and when it was submitted in the footer. World records get a gold card, other submissions take the colour of the standard they reached. In cases of new world records, Saphira will ping the `WR Feed` role.

## Livestreams

Saphira can detect players on the server who are streaming Crash Team Racing. Every time someone's Discord status changes to `Streaming` and they are playing CTR, Saphira will post the livestream information in a configurable channel (by default: `#livestreams`).

Players who are streaming CTR are also assigned the `Streaming` role. If they are no longer streaming CTR, the `Streaming` role is removed again.

**Note**: Only Twitch and YouTube are currently supported as streaming platforms.

## Invite Link Blocker

When sending a message in any text channel that contains a Discord invite link, the message will be removed. The only exception is when the sender has the `Saphi Team` role or when the sender is a Discord bot.

## Restricted Content for new Members

New members, who have been on the server for less than 12 hours (configurable), cannot send any message that contains a link, an attachment, an image or a video. The only exception is when the sender has the `Saphi Team` or the `Verified` role or when the sender is a Discord bot.

## Bot Trap

Spam bots tend to post in every channel they can see. Saphira can turn one channel into a trap: anyone who posts there is banned, and the ban deletes their messages from the last day across the server. Saphira then announces the ban in the trap channel. Bots and members with the `Saphi Team` role are exempt, so the team can leave a message there warning members not to post. Threads in the trap channel are part of the trap; a thread elsewhere is not, whatever its title.

The trap is off until a channel is set as `channels.bot_trap` in the [bot configuration](./setup.md). It can't be a channel Saphira uses for anything else. How many days of messages the ban deletes is set with `bot_trap.delete_message_days`.

## Member Count Celebration

Every 100 members Saphira will post a message in the main channel to celebrate the current member count. The main channel and the step can be configured in the [bot configuration](./setup.md).