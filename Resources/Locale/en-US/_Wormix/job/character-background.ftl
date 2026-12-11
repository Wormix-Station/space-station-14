# SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
# SPDX-License-Identifier: MIT
background-not-allow = According to your character's background, they cannot take this role.
background-allow = According to your character's background, they may play this role.



# Adding

cmd-addcharacterallow-help = CHARACTER_ID JOB
cmd-addcharacterallow-desc = Adds the player's character to the list allowing them to work the specified job

cmd-addcharacterdeny-help = CHARACTER_ID JOB
cmd-addcharacterdeny-desc = Adds the player's character to the list forbidding them from working the specified job



# Removing
cmd-remcharacterjoballow-help = CHARACTER_ID JOB
cmd-remcharacterjoballow-desc = Removes the player's character from the list allowing them to work the specified job

cmd-remcharacterjobdeny-help = CHARACTER_ID JOB
cmd-remcharacterjobdeny-desc = Removes the player's character from the list forbidding them from working the specified job


# Lists

cmd-lscharacterjobwhitelist-help = CHARACTER_ID
cmd-lscharacterjobwhitelist-desc = Shows all allows and denies a character has

cmd-lsplayercharacters-help = PLAYER
cmd-lsplayercharacters-desc = Shows all of the player's characters and their IDs



# Misc

cmd-job-does-not-exist = Prototype ID {{job}} was not found
cmd-characterjobadded-success = Restriction or allowance added successfully
cmd-characterjobremoved-success = Restriction or allowance removed successfully
cmd-characterjob-player-not-found = {{player}} was not found
cmd-characterjob-character-not-found = {{character}} was not found
cmd-characterjob-error = An error occurred
cmd-characterjob-error-exception = An error occurred: {$message}
cmd-lscharacterjobwhitelist-none-found = No restrictions found for this character


# Windows

characters-list-button = Characters
characters-list-title = Player characters: {$player}
characters-list-name = NAME
characters-list-status = Status
characters-list-open = Denies/Allows

character-whitelist-title = Character roles: {$player}
character-whitelist-error = Character not found
character-whitelist-none = none
character-whitelist-deny = deny
character-whitelist-allow = allow
character-whitelist-search = Search role...
character-whitelist-group = Group
character-whitelist-apply = Apply
character-whitelist-group-important = High-importance
