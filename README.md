# AdvancedNotify

A customizable notification system for Rust servers that provides a clean UI notification API for other plugins to use.

## Features

- ✨ Clean, modern notification UI
- 🎨 Fully customizable appearance (colors, sizes, positions)
- 📦 Multiple notification types (info, success, warning, error, generic)
- 🔌 Easy-to-use API for plugin developers
- ⏱️ Configurable display durations
- 📊 Automatic notification stacking and management
- 🖼️ Optional icon support
- 👥 Player-specific and broadcast capabilities

## Installation

1. Download `AdvancedNotify.cs`
2. Place it in your `oxide/plugins` or `carbon/plugins` directory
3. The plugin will generate a default configuration file on first load

## Configuration

The plugin creates a configuration file at `oxide/config/AdvancedNotify.json` (or `carbon/config/AdvancedNotify.json`).

### Default Configuration Structure

```json
{
  "Notification Height": 70.0,
  "Notification Width": 350.0,
  "X Margin (from right)": 20.0,
  "Y Margin (between notifications)": 10.0,
  "Starting Y Position (from top)": 100.0,
  "Default Duration (seconds)": 5.0,
  "Fade In Duration (seconds)": 0.3,
  "Fade Out Duration (seconds)": 0.3,
  "Max Notifications Per Player": 5,
  "Text Size": 14,
  "Title Text Size": 16,
  "Notification Types": {
    "info": {
      "Title": "INFO",
      "Background Color (R G B A)": "0.13 0.59 0.95 0.95",
      "Text Color (R G B A)": "1 1 1 1",
      "Title Color (R G B A)": "1 1 1 1",
      "Icon URL": "",
      "Use Icon": false
    },
    "success": {
      "Title": "SUCCESS",
      "Background Color (R G B A)": "0.30 0.69 0.31 0.95",
      "Text Color (R G B A)": "1 1 1 1",
      "Title Color (R G B A)": "1 1 1 1",
      "Icon URL": "",
      "Use Icon": false
    }
  }
}
```

### Color Format

Colors are in RGBA format with values from 0 to 1:
- `"1 0 0 1"` = Red (fully opaque)
- `"0 1 0 0.5"` = Green (50% transparent)
- `"0.13 0.59 0.95 0.95"` = Blue (95% opaque)

### Adding Custom Notification Types

You can add your own notification types in the config:

```json
"npc": {
  "Title": "NPC",
  "Background Color (R G B A)": "0.61 0.15 0.69 0.95",
  "Text Color (R G B A)": "1 1 1 1",
  "Title Color (R G B A)": "1 1 1 1",
  "Icon URL": "https://i.imgur.com/youricon.png",
  "Use Icon": true
}
```

## Permissions

- `advancednotify.see` - Allows players to see notifications (required for all notifications)
- `advancednotify.use` - Allows use of the `notify.show` command
- `advancednotify.player` - Allows use of the `notify.player` command (send to specific player)
- `advancednotify.all` - Allows use of the `notify.all` command (broadcast to all)

### Grant Permissions

```
oxide.grant user <username> advancednotify.see
oxide.grant group admin advancednotify.all
```

## Commands

### notify.show
Shows a notification to yourself (for testing).

**Usage:** `notify.show <type> <message>`

**Example:**
```
notify.show success You completed the quest!
notify.show warning Low health!
notify.show error Connection failed
```

### notify.player
Sends a notification to a specific player.

**Usage:** `notify.player <steamid> <type> <message>`

**Example:**
```
notify.player 76561198012345678 info Welcome to the server!
```

### notify.all
Broadcasts a notification to all players with the `advancednotify.see` permission.

**Usage:** `notify.all <type> <message>`

**Example:**
```
notify.all warning Server restart in 5 minutes!
```

## API for Plugin Developers

### Plugin Reference Setup

First, add a reference to AdvancedNotify in your plugin:

```csharp
[PluginReference]
private Plugin AdvancedNotify;
```

### Basic Usage Examples

#### Send Notification to a Player

```csharp
// Using BasePlayer object
AdvancedNotify?.Call("SendNotification", player, "success", "You completed the quest!");

// Using Steam ID (ulong)
AdvancedNotify?.Call("SendNotification", 76561198012345678uL, "info", "Welcome!");

// Using Steam ID (string)
AdvancedNotify?.Call("SendNotification", "76561198012345678", "warning", "Be careful!");
```

#### Send Notification with Custom Duration

```csharp
// Default duration is 5 seconds (from config), but you can override it
AdvancedNotify?.Call("SendNotification", player, "error", "This shows for 10 seconds", 10f);
```

#### Broadcast to All Players

```csharp
AdvancedNotify?.Call("BroadcastNotification", "info", "Server event starting soon!");

// With custom duration
AdvancedNotify?.Call("BroadcastNotification", "warning", "Purge begins in 30 seconds!", 15f);
```

### Notification Types

The default types are:
- `info` - Blue, for informational messages
- `success` - Green, for success/completion messages
- `warning` - Orange, for warnings
- `error` - Red, for errors/failures
- `generic` - Gray, for general messages

You can also use custom types defined in the config!

### Complete Integration Example

Here's a complete example plugin that uses AdvancedNotify:

```csharp
using Oxide.Core.Plugins;
using Oxide.Core;

namespace Oxide.Plugins
{
    [Info("MyPlugin", "YourName", "1.0.0")]
    class MyPlugin : RustPlugin
    {
        [PluginReference]
        private Plugin AdvancedNotify;

        void OnPlayerConnected(BasePlayer player)
        {
            // Welcome notification
            AdvancedNotify?.Call("SendNotification", player, "info", $"Welcome {player.displayName}!");
        }

        void OnEntityDeath(BaseCombatEntity entity, HitInfo info)
        {
            var attacker = info?.InitiatorPlayer;
            if (attacker != null && entity is BasePlayer victim)
            {
                // Kill notification
                AdvancedNotify?.Call("SendNotification", attacker, "success", $"You killed {victim.displayName}");
            }
        }

        [ChatCommand("heal")]
        void HealCommand(BasePlayer player, string command, string[] args)
        {
            player.Heal(100f);
            AdvancedNotify?.Call("SendNotification", player, "success", "You have been healed!", 3f);
        }

        [ConsoleCommand("server.announce")]
        void AnnounceCommand(ConsoleSystem.Arg arg)
        {
            if (!arg.IsAdmin) return;
            
            string message = arg.GetString(0);
            AdvancedNotify?.Call("BroadcastNotification", "info", message, 10f);
        }
    }
}
```

### Checking if AdvancedNotify is Loaded

```csharp
void OnServerInitialized()
{
    if (AdvancedNotify == null || !AdvancedNotify.IsLoaded)
    {
        PrintWarning("AdvancedNotify is not loaded! Notifications will not work.");
    }
}
```

### Error Handling

Always use the null-conditional operator (`?.`) when calling AdvancedNotify to prevent errors if the plugin isn't loaded:

```csharp
// Good - won't crash if AdvancedNotify isn't loaded
AdvancedNotify?.Call("SendNotification", player, "info", "Hello!");

// Bad - will crash if AdvancedNotify isn't loaded
AdvancedNotify.Call("SendNotification", player, "info", "Hello!");
```

## API Reference

### SendNotification

Sends a notification to a specific player.

**Signatures:**
```csharp
void SendNotification(BasePlayer player, string type, string message, float duration = -1)
void SendNotification(ulong userId, string type, string message, float duration = -1)
void SendNotification(string userId, string type, string message, float duration = -1)
```

**Parameters:**
- `player/userId` - The target player
- `type` - Notification type (info, success, warning, error, generic, or custom)
- `message` - The message to display
- `duration` - (Optional) How long to show the notification in seconds. Use -1 for default duration

### BroadcastNotification

Broadcasts a notification to all players with the `advancednotify.see` permission.

**Signature:**
```csharp
void BroadcastNotification(string type, string message, float duration = -1)
```

**Parameters:**
- `type` - Notification type
- `message` - The message to display
- `duration` - (Optional) How long to show the notification in seconds. Use -1 for default duration

## Troubleshooting

### Notifications not showing up

1. **Check permissions** - Players need `advancednotify.see` permission
   ```
   oxide.grant user <username> advancednotify.see
   ```

2. **Verify plugin is loaded**
   ```
   oxide.plugins
   ```
   Should show "AdvancedNotify" in the list

3. **Check console for errors**
   Look for any error messages related to AdvancedNotify

### Notifications overlap or position is wrong

Adjust the positioning values in the config:
- `Starting Y Position` - Controls where the first notification appears
- `Y Margin` - Space between stacked notifications
- `X Margin` - Distance from the right edge of screen

### Custom notification type not working

1. Make sure you've added it to the config under "Notification Types"
2. Reload the config: `oxide.reload AdvancedNotify`
3. Check that the type name matches exactly (case-insensitive)

## Support

For issues, questions, or feature requests, please contact the plugin author.

## Changelog

### Version 1.0.0
- Initial release
- Basic notification system
- Multiple notification types
- API for other plugins
- Configurable appearance
- Player-specific and broadcast support
