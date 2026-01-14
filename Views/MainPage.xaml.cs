using Killer_Of_MAX.Models;
using Killer_Of_MAX.Services;
using Microsoft.Maui.Storage;
using Microsoft.Maui.Controls;
using SQLite;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;

namespace Killer_Of_MAX
{
    public partial class MainPage : ContentPage
    {
        readonly ObservableCollection<Peer> _peers = new();
        PeerDiscoveryService _discovery;
        TcpChatService _chat;
        Peer _selectedPeer;
        bool _emojiPanelVisible = false;
        const int MaxMessageLength = 200;
        Dictionary<string, string> _customPeerNames = new();
        SQLiteAsyncConnection _db;

        public MainPage()
        {
            InitializeComponent();
            _ = InitDatabaseAsync(); 
            LoadPeerNames();

            PeersList.ItemsSource = _peers;
            PeerSearch.TextChanged += PeerSearch_TextChanged;

            LoadEmojiPanel();
            StartServices();
        }

        async Task InitDatabaseAsync()
        {
            try
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, "chat.db3");
                _db = new SQLiteAsyncConnection(path);

                await _db.EnableWriteAheadLoggingAsync();

                await _db.CreateTableAsync<ChatMessage>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Database init error: {ex.Message}");
            }
        }

        async Task<bool> EnsureDatabaseInitialized()
        {
            if (_db == null)
            {
                await InitDatabaseAsync();
            }
            return _db != null;
        }





        void OnMessageReceived(ChatMessage msg)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    msg.IsLocal = false;

                    System.Diagnostics.Debug.WriteLine($"Received message from PeerId: {msg.PeerId}, From: {msg.From}");

                    if (_selectedPeer != null && _selectedPeer.UserId == msg.PeerId)
                    {
                        await AddMessageToUI(msg);
                    }

                    if (await EnsureDatabaseInitialized())
                    {
                        await _db.InsertAsync(msg);
                        System.Diagnostics.Debug.WriteLine($"Message saved to DB with PeerId: {msg.PeerId}");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error receiving message: {ex.Message}");
                }
            });
        }



        async Task AddMessageToUI(ChatMessage msg)
        {
            var bubbleColor = msg.IsLocal ? Color.FromArgb("#c8facc") : Color.FromArgb("#e5e5e5");
            var layout = new Frame
            {
                Padding = 8,
                CornerRadius = 8,
                BackgroundColor = bubbleColor,
                HorizontalOptions = msg.IsLocal ? LayoutOptions.End : LayoutOptions.Start
            };

            var stack = new StackLayout();

            stack.Children.Add(new Label
            {
                Text = msg.IsLocal ? "Вы" : msg.From,
                FontAttributes = FontAttributes.Bold,
                FontSize = 12
            });

            if (msg.Type == ChatMessageType.Text)
                stack.Children.Add(new Label { Text = msg.Text, FontSize = 14 });
            else if (msg.Type == ChatMessageType.Image && msg.ImageBytes != null)
                stack.Children.Add(new Image
                {
                    Source = ImageSource.FromStream(() => new MemoryStream(msg.ImageBytes)),
                    MaximumHeightRequest = 200,
                    Aspect = Aspect.AspectFit
                });

            stack.Children.Add(new Label
            {
                Text = msg.TimestampUtc.ToString("HH:mm"),
                FontSize = 10,
                Opacity = 0.6
            });

            layout.Content = stack;
            MessagesContainer.Children.Add(layout);

            await Task.Delay(200);
            await ScrollToBottom();
        }

        async Task ScrollToBottom()
        {
            try
            {
                await MessagesScrollView.ScrollToAsync(0, double.MaxValue, true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Scroll error: {ex.Message}");
            }
        }

        async void LoadMessages(string peerId)
        {
            try
            {
                MessagesContainer.Children.Clear();

                if (!await EnsureDatabaseInitialized())
                    return;

                System.Diagnostics.Debug.WriteLine($"Loading messages for PeerId: {peerId}");

                var msgs = await _db.Table<ChatMessage>()
                    .Where(m => m.PeerId == peerId)
                    .OrderBy(m => m.TimestampUtc)
                    .ToListAsync();

                System.Diagnostics.Debug.WriteLine($"Found {msgs.Count} messages for PeerId: {peerId}");

                foreach (var m in msgs)
                {
                    System.Diagnostics.Debug.WriteLine($"Message: IsLocal={m.IsLocal}, From={m.From}, Text={m.Text}");

                    var bubbleColor = m.IsLocal ? Color.FromArgb("#c8facc") : Color.FromArgb("#e5e5e5");
                    var layout = new Frame
                    {
                        Padding = 8,
                        CornerRadius = 8,
                        BackgroundColor = bubbleColor,
                        HorizontalOptions = m.IsLocal ? LayoutOptions.End : LayoutOptions.Start
                    };

                    var stack = new StackLayout();

                    stack.Children.Add(new Label
                    {
                        Text = m.IsLocal ? "Вы" : m.From,
                        FontAttributes = FontAttributes.Bold,
                        FontSize = 12
                    });

                    if (m.Type == ChatMessageType.Text)
                        stack.Children.Add(new Label { Text = m.Text, FontSize = 14 });
                    else if (m.Type == ChatMessageType.Image && m.ImageBytes != null)
                        stack.Children.Add(new Image
                        {
                            Source = ImageSource.FromStream(() => new MemoryStream(m.ImageBytes)),
                            MaximumHeightRequest = 200,
                            Aspect = Aspect.AspectFit
                        });

                    stack.Children.Add(new Label
                    {
                        Text = m.TimestampUtc.ToString("HH:mm"),
                        FontSize = 10,
                        Opacity = 0.6
                    });

                    layout.Content = stack;
                    MessagesContainer.Children.Add(layout);
                }

                await Task.Delay(300);
                await ScrollToBottom();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading messages: {ex.Message}");
                await DisplayAlert("Ошибка", $"Не удалось загрузить сообщения: {ex.Message}", "OK");
            }
        }



        private async void OnPickImage(object sender, EventArgs e)
        {
            if (_selectedPeer == null)
            {
                await DisplayAlert("Ошибка", "Сначала выберите собеседника", "OK");
                return;
            }

            try
            {
                var result = await FilePicker.PickAsync(new PickOptions { PickerTitle = "Выберите изображение" });
                if (result == null) return;

                using var stream = await result.OpenReadAsync();
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                var bytes = ms.ToArray();

                var msg = new ChatMessage
                {
                    PeerId = _selectedPeer.UserId,
                    From = "Я",
                    IsLocal = true,
                    Type = ChatMessageType.Image,
                    ImageBytes = bytes,
                    TimestampUtc = DateTime.UtcNow
                };

                await AddMessageToUI(msg);

                if (await EnsureDatabaseInitialized())
                {
                    await _db.InsertAsync(msg);
                }

                await _chat.SendImageAsync(_selectedPeer, bytes);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private void OnEmojiToggleClicked(object sender, EventArgs e)
        {
            _emojiPanelVisible = !_emojiPanelVisible;
            EmojiPanel.IsVisible = _emojiPanelVisible;
        }

        private void OnEmojiClicked(object sender, EventArgs e)
        {
            if (sender is Button b)
                MessageEntry.Text += b.Text;
        }

        void LoadEmojiPanel()
        {
            string[] emojis =
            {
                "😀","😁","😂","🤣","😊","😍","😘","😜","🤩","😎",
                "😢","😭","😡","🤔","🙃","😇","🥳","😱","😴","🤤",
                "👍","👎","👏","🙌","🙏","💪","🔥","💯","❤️","💔",
                "🐶","🐱","🐻","🐼","🦊","🐸","🐵","🐥","🦄","🐷",
                "🍕","🍔","🍟","🌭","🍣","🍪","🍩","🍎","🍉","🍇"
            };

            int col = 0, row = 0;
            foreach (var emoji in emojis)
            {
                var btn = new Button
                {
                    Text = emoji,
                    FontSize = 26,
                    Padding = new Thickness(5),
                    BackgroundColor = Colors.Transparent
                };
                btn.Clicked += OnEmojiClicked;
                EmojiGrid.Add(btn, col, row);
                col++;
                if (col >= 8)
                {
                    col = 0;
                    row++;
                }
            }
        }

        private void OnMessageEntryTextChanged(object sender, TextChangedEventArgs e)
        {
            if (MessageEntry.Text?.Length > MaxMessageLength)
            {
                MessageEntry.Text = e.OldTextValue;
                DisplayAlert("Лимит", $"Максимум {MaxMessageLength} символов.", "OK");
            }
        }

        private void OnRefreshClicked(object sender, EventArgs e)
        {
            _peers.Clear();
        }

        private void PeerSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            var q = e.NewTextValue?.ToLowerInvariant() ?? "";
            if (string.IsNullOrWhiteSpace(q))
                PeersList.ItemsSource = _peers;
            else
                PeersList.ItemsSource = _peers
                    .Where(p => (p.DisplayName ?? "").ToLowerInvariant().Contains(q)
                             || p.EndPoint?.Address.ToString().Contains(q) == true)
                    .ToList();
        }

        void SavePeerNames()
        {
            try
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, "peers_names.json");
                File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(_customPeerNames));
            }
            catch { }
        }

        void LoadPeerNames()
        {
            try
            {
                var path = Path.Combine(FileSystem.AppDataDirectory, "peers_names.json");
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    _customPeerNames = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
                }
            }
            catch { _customPeerNames = new(); }
        }



        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            try { _discovery?.Dispose(); } catch { }
            try { _chat?.Dispose(); } catch { }
        }
        void OnPeerDiscovered(Peer p)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_customPeerNames.TryGetValue(p.UserId, out var saved))
                    p.DisplayName = saved;

                var existing = _peers.FirstOrDefault(x => x.UserId == p.UserId);
                if (existing == null)
                {
                    _peers.Add(p);
                }
                else
                {
                    existing.SessionId = p.SessionId;
                    existing.EndPoint = p.EndPoint;
                    existing.LastSeenUtc = DateTime.UtcNow;
                    existing.DisplayName = p.DisplayName;
                }
            });
        }

        void StartServices()
        {
            var myName = UserIdentityService.GetOrCreateUserName();
            _discovery = new PeerDiscoveryService(myName);
            _discovery.PeerDiscovered += OnPeerDiscovered;

            _chat = new TcpChatService(myName);
            _chat.MessageReceived += OnMessageReceived;
        }

        private void PeersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedPeer = e.CurrentSelection?.FirstOrDefault() as Peer;
            if (_selectedPeer != null)
            {
                ConversationHeader.Text = $"Разговор с {_selectedPeer.DisplayName}";
                LoadMessages(_selectedPeer.UserId);
            }
            else ConversationHeader.Text = "Выберите собеседника";
        }

        private async void OnSendClicked(object sender, EventArgs e)
        {
            if (_selectedPeer == null)
            {
                await DisplayAlert("Ошибка", "Сначала выберите собеседника", "OK");
                return;
            }

            var text = MessageEntry.Text;
            if (string.IsNullOrWhiteSpace(text)) return;

            try
            {
                var msg = new ChatMessage
                {
                    PeerId = _selectedPeer.UserId,
                    From = "Я",
                    IsLocal = true,
                    Type = ChatMessageType.Text,
                    Text = text,
                    TimestampUtc = DateTime.UtcNow
                };

                await AddMessageToUI(msg);

                if (await EnsureDatabaseInitialized())
                {
                    await _db.InsertAsync(msg);
                }

                await _chat.SendTextAsync(_selectedPeer, text);
                MessageEntry.Text = string.Empty;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", $"Не удалось отправить сообщение: {ex.Message}", "OK");
            }
        }

        private async void OnPeerDoubleTapped(object sender, EventArgs e)
        {
            if (sender is VisualElement ve && ve.BindingContext is Peer peer)
            {
                string newName = await DisplayPromptAsync("Переименование", $"Новое имя для {peer.DisplayName}:", "Сохранить", "Отмена", initialValue: peer.DisplayName);
                if (!string.IsNullOrWhiteSpace(newName))
                {
                    peer.DisplayName = newName.Trim();
                    _customPeerNames[peer.UserId] = peer.DisplayName; 
                    SavePeerNames();

                    PeersList.ItemsSource = null;
                    PeersList.ItemsSource = _peers;

                    if (_selectedPeer != null && _selectedPeer.UserId == peer.UserId)
                        ConversationHeader.Text = $"Разговор с {peer.DisplayName}";
                }
            }
        }

    }
}
