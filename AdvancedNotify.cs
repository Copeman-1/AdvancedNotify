using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oxide.Core;
using Oxide.Core.Libraries.Covalence;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("AdvancedNotify", "Copeman", "1.0.0")]
    [Description("Customizable notification system that other plugins can use via API")]
    class AdvancedNotify : RustPlugin
    {
        #region Fields

        private static AdvancedNotify _instance;
        private const string PermissionSee = "advancednotify.see";
        private const string PermissionUse = "advancednotify.use";
        private const string PermissionPlayer = "advancednotify.player";
        private const string PermissionAll = "advancednotify.all";

        private Dictionary<ulong, List<ActiveNotification>> playerNotifications = new Dictionary<ulong, List<ActiveNotification>>();

        #endregion

        #region Configuration

        private Configuration config;

        private class Configuration
        {
            [JsonProperty("Notification Height")]
            public float Height { get; set; } = 70f;

            [JsonProperty("Notification Width")]
            public float Width { get; set; } = 350f;

            [JsonProperty("X Margin (from right)")]
            public float MarginX { get; set; } = 20f;

            [JsonProperty("Y Margin (between notifications)")]
            public float MarginY { get; set; } = 10f;

            [JsonProperty("Starting Y Position (from top)")]
            public float StartY { get; set; } = 100f;

            [JsonProperty("Default Duration (seconds)")]
            public float DefaultDuration { get; set; } = 5f;

            [JsonProperty("Fade In Duration (seconds)")]
            public float FadeInDuration { get; set; } = 0.3f;

            [JsonProperty("Fade Out Duration (seconds)")]
            public float FadeOutDuration { get; set; } = 0.3f;

            [JsonProperty("Max Notifications Per Player")]
            public int MaxNotifications { get; set; } = 5;

            [JsonProperty("Text Size")]
            public int TextSize { get; set; } = 14;

            [JsonProperty("Title Text Size")]
            public int TitleTextSize { get; set; } = 16;

            [JsonProperty("Notification Types")]
            public Dictionary<string, NotificationType> NotificationTypes { get; set; } = new Dictionary<string, NotificationType>
            {
                ["info"] = new NotificationType
                {
                    Title = "INFO",
                    BackgroundColor = "0.13 0.59 0.95 0.95",
                    TextColor = "1 1 1 1",
                    TitleColor = "1 1 1 1",
                    IconUrl = "",
                    UseIcon = false
                },
                ["success"] = new NotificationType
                {
                    Title = "SUCCESS",
                    BackgroundColor = "0.30 0.69 0.31 0.95",
                    TextColor = "1 1 1 1",
                    TitleColor = "1 1 1 1",
                    IconUrl = "",
                    UseIcon = false
                },
                ["warning"] = new NotificationType
                {
                    Title = "WARNING",
                    BackgroundColor = "1 0.60 0 0.95",
                    TextColor = "1 1 1 1",
                    TitleColor = "1 1 1 1",
                    IconUrl = "",
                    UseIcon = false
                },
                ["error"] = new NotificationType
                {
                    Title = "ERROR",
                    BackgroundColor = "0.96 0.26 0.21 0.95",
                    TextColor = "1 1 1 1",
                    TitleColor = "1 1 1 1",
                    IconUrl = "",
                    UseIcon = false
                },
                ["generic"] = new NotificationType
                {
                    Title = "",
                    BackgroundColor = "0.2 0.2 0.2 0.95",
                    TextColor = "1 1 1 1",
                    TitleColor = "1 1 1 1",
                    IconUrl = "",
                    UseIcon = false
                }
            };
        }

        private class NotificationType
        {
            [JsonProperty("Title")]
            public string Title { get; set; }

            [JsonProperty("Background Color (R G B A)")]
            public string BackgroundColor { get; set; }

            [JsonProperty("Text Color (R G B A)")]
            public string TextColor { get; set; }

            [JsonProperty("Title Color (R G B A)")]
            public string TitleColor { get; set; }

            [JsonProperty("Icon URL")]
            public string IconUrl { get; set; }

            [JsonProperty("Use Icon")]
            public bool UseIcon { get; set; }
        }

        protected override void LoadConfig()
        {
            base.LoadConfig();
            try
            {
                config = Config.ReadObject<Configuration>();
                if (config == null)
                {
                    LoadDefaultConfig();
                }
            }
            catch
            {
                PrintError("Configuration file is corrupt! Generating new config...");
                LoadDefaultConfig();
            }
            SaveConfig();
        }

        protected override void LoadDefaultConfig()
        {
            config = new Configuration();
        }

        protected override void SaveConfig()
        {
            Config.WriteObject(config);
        }

        #endregion

        #region Oxide Hooks

        void Init()
        {
            _instance = this;
            permission.RegisterPermission(PermissionSee, this);
            permission.RegisterPermission(PermissionUse, this);
            permission.RegisterPermission(PermissionPlayer, this);
            permission.RegisterPermission(PermissionAll, this);

            Puts("AdvancedNotify loaded. Other plugins can now use the notification API.");
        }

        void Unload()
        {
            // Clean up all active notifications
            foreach (var player in BasePlayer.activePlayerList)
            {
                DestroyAllNotifications(player);
            }
            
            _instance = null;
        }

        void OnPlayerDisconnected(BasePlayer player)
        {
            if (player == null) return;
            
            DestroyAllNotifications(player);
            playerNotifications.Remove(player.userID);
        }

        #endregion

        #region Commands

        [Command("notify.show")]
        void ShowNotifyCommand(IPlayer player, string command, string[] args)
        {
            if (!player.HasPermission(PermissionUse))
            {
                player.Reply("You don't have permission to use this command.");
                return;
            }

            if (args.Length < 2)
            {
                player.Reply("Usage: notify.show <type> <message>");
                player.Reply($"Available types: {string.Join(", ", config.NotificationTypes.Keys)}");
                return;
            }

            var type = args[0].ToLower();
            var message = string.Join(" ", args.Skip(1));

            var basePlayer = player.Object as BasePlayer;
            if (basePlayer == null) return;

            ShowNotification(basePlayer, type, message);
            player.Reply($"Notification shown: [{type}] {message}");
        }

        [Command("notify.player")]
        void NotifyPlayerCommand(IPlayer player, string command, string[] args)
        {
            if (!player.HasPermission(PermissionPlayer))
            {
                player.Reply("You don't have permission to use this command.");
                return;
            }

            if (args.Length < 3)
            {
                player.Reply("Usage: notify.player <steamid> <type> <message>");
                return;
            }

            ulong targetId;
            if (!ulong.TryParse(args[0], out targetId))
            {
                player.Reply("Invalid Steam ID.");
                return;
            }

            var target = BasePlayer.FindByID(targetId);
            if (target == null)
            {
                player.Reply("Player not found or not online.");
                return;
            }

            var type = args[1].ToLower();
            var message = string.Join(" ", args.Skip(2));

            ShowNotification(target, type, message);
            player.Reply($"Notification sent to {target.displayName}");
        }

        [Command("notify.all")]
        void NotifyAllCommand(IPlayer player, string command, string[] args)
        {
            if (!player.HasPermission(PermissionAll))
            {
                player.Reply("You don't have permission to use this command.");
                return;
            }

            if (args.Length < 2)
            {
                player.Reply("Usage: notify.all <type> <message>");
                return;
            }

            var type = args[0].ToLower();
            var message = string.Join(" ", args.Skip(1));

            int count = 0;
            foreach (var target in BasePlayer.activePlayerList)
            {
                if (HasPermissionToSee(target))
                {
                    ShowNotification(target, type, message);
                    count++;
                }
            }

            player.Reply($"Notification sent to {count} player(s)");
        }

        #endregion

        #region API Methods

        // Main API method - can be called by other plugins
        private void ShowNotification(BasePlayer player, string type, string message, float? duration = null)
        {
            if (player == null || !player.IsConnected) return;
            if (!HasPermissionToSee(player)) return;

            type = type.ToLower();
            if (!config.NotificationTypes.ContainsKey(type))
            {
                type = "generic";
            }

            var notificationType = config.NotificationTypes[type];
            var notificationDuration = duration ?? config.DefaultDuration;

            AddNotification(player, notificationType, message, notificationDuration);
        }

        // Overloads for easier use
        private void ShowNotification(ulong userId, string type, string message, float? duration = null)
        {
            var player = BasePlayer.FindByID(userId);
            if (player != null)
            {
                ShowNotification(player, type, message, duration);
            }
        }

        private void ShowNotification(string userId, string type, string message, float? duration = null)
        {
            if (ulong.TryParse(userId, out ulong id))
            {
                ShowNotification(id, type, message, duration);
            }
        }

        // Broadcast to all players
        private void BroadcastNotification(string type, string message, float? duration = null)
        {
            foreach (var player in BasePlayer.activePlayerList)
            {
                if (HasPermissionToSee(player))
                {
                    ShowNotification(player, type, message, duration);
                }
            }
        }

        #endregion

        #region Notification Management

        private class ActiveNotification
        {
            public string PanelName { get; set; }
            public float StartTime { get; set; }
            public float Duration { get; set; }
            public int Index { get; set; }
        }

        private void AddNotification(BasePlayer player, NotificationType type, string message, float duration)
        {
            if (!playerNotifications.ContainsKey(player.userID))
            {
                playerNotifications[player.userID] = new List<ActiveNotification>();
            }

            var notifications = playerNotifications[player.userID];

            // Remove oldest notification if at max
            if (notifications.Count >= config.MaxNotifications)
            {
                var oldest = notifications.First();
                DestroyNotification(player, oldest);
                notifications.RemoveAt(0);
            }

            // Create new notification
            var panelName = $"AdvancedNotify_{player.userID}_{UnityEngine.Random.Range(0, 999999)}";
            var index = notifications.Count;

            var notification = new ActiveNotification
            {
                PanelName = panelName,
                StartTime = Time.realtimeSinceStartup,
                Duration = duration,
                Index = index
            };

            notifications.Add(notification);

            // Create UI
            CreateNotificationUI(player, panelName, type, message, index);

            // Schedule destruction
            timer.Once(duration, () =>
            {
                if (player != null && player.IsConnected)
                {
                    DestroyNotification(player, notification);
                    if (playerNotifications.ContainsKey(player.userID))
                    {
                        playerNotifications[player.userID].Remove(notification);
                        RepositionNotifications(player);
                    }
                }
            });
        }

        private void CreateNotificationUI(BasePlayer player, string panelName, NotificationType type, string message, int index)
        {
            var container = new CuiElementContainer();

            // Calculate position (from top right)
            float yPos = config.StartY + (index * (config.Height + config.MarginY));
            float xMin = 1f - ((config.Width + config.MarginX) / 1920f);
            float xMax = 1f - (config.MarginX / 1920f);
            float yMin = 1f - ((yPos + config.Height) / 1080f);
            float yMax = 1f - (yPos / 1080f);

            // Main panel
            container.Add(new CuiPanel
            {
                Image = { Color = type.BackgroundColor },
                RectTransform = { AnchorMin = $"{xMin} {yMin}", AnchorMax = $"{xMax} {yMax}" },
                CursorEnabled = false
            }, "Hud", panelName);

            // Icon (if enabled)
            float textXMin = 0.02f;
            if (type.UseIcon && !string.IsNullOrEmpty(type.IconUrl))
            {
                container.Add(new CuiElement
                {
                    Parent = panelName,
                    Components =
                    {
                        new CuiRawImageComponent { Url = type.IconUrl },
                        new CuiRectTransformComponent { AnchorMin = "0.02 0.15", AnchorMax = "0.15 0.85" }
                    }
                });
                textXMin = 0.18f;
            }

            // Title (if exists)
            if (!string.IsNullOrEmpty(type.Title))
            {
                container.Add(new CuiLabel
                {
                    Text = { Text = type.Title, FontSize = config.TitleTextSize, Align = TextAnchor.UpperLeft, Color = type.TitleColor },
                    RectTransform = { AnchorMin = $"{textXMin} 0.55", AnchorMax = "0.98 0.95" }
                }, panelName);

                // Message below title
                container.Add(new CuiLabel
                {
                    Text = { Text = message, FontSize = config.TextSize, Align = TextAnchor.UpperLeft, Color = type.TextColor },
                    RectTransform = { AnchorMin = $"{textXMin} 0.05", AnchorMax = "0.98 0.50" }
                }, panelName);
            }
            else
            {
                // Message centered
                container.Add(new CuiLabel
                {
                    Text = { Text = message, FontSize = config.TextSize, Align = TextAnchor.MiddleLeft, Color = type.TextColor },
                    RectTransform = { AnchorMin = $"{textXMin} 0.05", AnchorMax = "0.98 0.95" }
                }, panelName);
            }

            CuiHelper.AddUi(player, container);
        }

        private void DestroyNotification(BasePlayer player, ActiveNotification notification)
        {
            if (player != null && player.IsConnected)
            {
                CuiHelper.DestroyUi(player, notification.PanelName);
            }
        }

        private void DestroyAllNotifications(BasePlayer player)
        {
            if (!playerNotifications.ContainsKey(player.userID)) return;

            foreach (var notification in playerNotifications[player.userID])
            {
                CuiHelper.DestroyUi(player, notification.PanelName);
            }

            playerNotifications[player.userID].Clear();
        }

        private void RepositionNotifications(BasePlayer player)
        {
            if (!playerNotifications.ContainsKey(player.userID)) return;

            var notifications = playerNotifications[player.userID];
            
            for (int i = 0; i < notifications.Count; i++)
            {
                notifications[i].Index = i;
            }
        }

        private bool HasPermissionToSee(BasePlayer player)
        {
            return permission.UserHasPermission(player.UserIDString, PermissionSee) || player.IsAdmin;
        }

        #endregion

        #region Helpers

        [HookMethod("SendNotification")]
        public void SendNotification(BasePlayer player, string type, string message, float duration = -1)
        {
            ShowNotification(player, type, message, duration > 0 ? duration : (float?)null);
        }

        [HookMethod("SendNotification")]
        public void SendNotification(ulong userId, string type, string message, float duration = -1)
        {
            ShowNotification(userId, type, message, duration > 0 ? duration : (float?)null);
        }

        [HookMethod("SendNotification")]
        public void SendNotification(string userId, string type, string message, float duration = -1)
        {
            ShowNotification(userId, type, message, duration > 0 ? duration : (float?)null);
        }

        [HookMethod("BroadcastNotification")]
        public void BroadcastNotificationHook(string type, string message, float duration = -1)
        {
            BroadcastNotification(type, message, duration > 0 ? duration : (float?)null);
        }

        #endregion
    }
}