using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using VolleyballManager.Core.Models;

namespace VolleyballManager.Wpf.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private int _nextPlayerId = 1;
        private int _nextTeamId = 1;
        private int _nextEventId = 1;

        private string _playerName = string.Empty;
        private Gender _playerGender = Gender.Male;
        private string _playerJerseyNumber = string.Empty;
        private PlayerStatus _playerStatus = PlayerStatus.Active;

        private string _teamName = string.Empty;

        private EventType _eventType = EventType.Training;
        private string _eventTitle = string.Empty;
        private DateTime _eventDate = DateTime.Today;
        private string _eventTime = "18:00";
        private string _eventLocation = string.Empty;
        private string _eventMinParticipants = "6";
        private string _eventMaxParticipants = "12";

        public ObservableCollection<Player> Players { get; } = new();
        public ObservableCollection<Team> Teams { get; } = new();
        public ObservableCollection<VolleyEvent> Events { get; } = new();

        public Array Genders => Enum.GetValues(typeof(Gender));
        public Array PlayerStatuses => Enum.GetValues(typeof(PlayerStatus));
        public Array EventTypes => Enum.GetValues(typeof(EventType));

        public string PlayerName
        {
            get => _playerName;
            set { _playerName = value; OnPropertyChanged(); }
        }

        public Gender PlayerGender
        {
            get => _playerGender;
            set { _playerGender = value; OnPropertyChanged(); }
        }

        public string PlayerJerseyNumber
        {
            get => _playerJerseyNumber;
            set { _playerJerseyNumber = value; OnPropertyChanged(); }
        }

        public PlayerStatus PlayerStatus
        {
            get => _playerStatus;
            set { _playerStatus = value; OnPropertyChanged(); }
        }

        public string TeamName
        {
            get => _teamName;
            set { _teamName = value; OnPropertyChanged(); }
        }

        public EventType EventType
        {
            get => _eventType;
            set { _eventType = value; OnPropertyChanged(); }
        }

        public string EventTitle
        {
            get => _eventTitle;
            set { _eventTitle = value; OnPropertyChanged(); }
        }

        public DateTime EventDate
        {
            get => _eventDate;
            set { _eventDate = value; OnPropertyChanged(); }
        }

        public string EventTime
        {
            get => _eventTime;
            set { _eventTime = value; OnPropertyChanged(); }
        }

        public string EventLocation
        {
            get => _eventLocation;
            set { _eventLocation = value; OnPropertyChanged(); }
        }

        public string EventMinParticipants
        {
            get => _eventMinParticipants;
            set { _eventMinParticipants = value; OnPropertyChanged(); }
        }

        public string EventMaxParticipants
        {
            get => _eventMaxParticipants;
            set { _eventMaxParticipants = value; OnPropertyChanged(); }
        }

        public ICommand AddPlayerCommand { get; }
        public ICommand AddTeamCommand { get; }
        public ICommand AddEventCommand { get; }

        public MainViewModel()
        {
            AddPlayerCommand = new RelayCommand(_ => AddPlayer());
            AddTeamCommand = new RelayCommand(_ => AddTeam());
            AddEventCommand = new RelayCommand(_ => AddEvent());
        }

        private void AddPlayer()
        {
            if (string.IsNullOrWhiteSpace(PlayerName))
            {
                MessageBox.Show("Please enter player name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(PlayerJerseyNumber, out int jerseyNumber) || jerseyNumber <= 0)
            {
                MessageBox.Show("Please enter a valid jersey number.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Players.Add(new Player
            {
                Id = _nextPlayerId++,
                Name = PlayerName.Trim(),
                Gender = PlayerGender,
                JerseyNumber = jerseyNumber,
                Status = PlayerStatus
            });

            PlayerName = string.Empty;
            PlayerJerseyNumber = string.Empty;
            PlayerGender = Gender.Male;
            PlayerStatus = PlayerStatus.Active;
        }

        private void AddTeam()
        {
            if (string.IsNullOrWhiteSpace(TeamName))
            {
                MessageBox.Show("Please enter team name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Teams.Add(new Team
            {
                Id = _nextTeamId++,
                Name = TeamName.Trim()
            });

            TeamName = string.Empty;
        }

        private void AddEvent()
        {
            if (string.IsNullOrWhiteSpace(EventTitle) || string.IsNullOrWhiteSpace(EventLocation))
            {
                MessageBox.Show("Please enter event title and location.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TimeSpan.TryParse(EventTime, out TimeSpan time))
            {
                MessageBox.Show("Please enter time in HH:mm format.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(EventMinParticipants, out int minParticipants) ||
                !int.TryParse(EventMaxParticipants, out int maxParticipants) ||
                minParticipants <= 0 || maxParticipants < minParticipants)
            {
                MessageBox.Show("Please enter valid min and max participants.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Events.Add(new VolleyEvent
            {
                Id = _nextEventId++,
                Type = EventType,
                Title = EventTitle.Trim(),
                DateTime = EventDate.Date.Add(time),
                Location = EventLocation.Trim(),
                MinParticipants = minParticipants,
                MaxParticipants = maxParticipants
            });

            EventTitle = string.Empty;
            EventLocation = string.Empty;
            EventDate = DateTime.Today;
            EventTime = "18:00";
            EventMinParticipants = "6";
            EventMaxParticipants = "12";
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}