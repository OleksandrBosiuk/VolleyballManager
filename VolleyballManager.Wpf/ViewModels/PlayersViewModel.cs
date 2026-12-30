using VolleyballManager.Core.Resources;
using System.Collections.ObjectModel;
using VolleyballManager.Core.Models;
using VolleyballManager.Core.Services;
using VolleyballManager.Wpf.Services;

namespace VolleyballManager.Wpf.ViewModels;

/// <summary>"Players" tab: add, edit, delete and search players.</summary>
public class PlayersViewModel : ViewModelBase
{
    private List<PlayerRow> _allPlayers = new();
    private PlayerRow? _selectedPlayer;
    private string _searchText = string.Empty;
    private string _name = string.Empty;
    private Gender _gender = Gender.Male;
    private PlayerStatus _status = PlayerStatus.Active;

    public PlayersViewModel(IVolleyballService service, IDialogService dialogs) : base(service, dialogs)
    {
        AddCommand = new RelayCommand(Add);
        SaveCommand = new RelayCommand(Save);
        DeleteCommand = new RelayCommand(Delete);
        NewCommand = new RelayCommand(ClearForm);
    }

    public ObservableCollection<PlayerRow> Players { get; } = new();

    public Gender[] Genders { get; } = Enum.GetValues<Gender>();
    public PlayerStatus[] Statuses { get; } = Enum.GetValues<PlayerStatus>();

    public RelayCommand AddCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand NewCommand { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>Player selected in the table. Selecting one loads its data into the form for editing.</summary>
    public PlayerRow? SelectedPlayer
    {
        get => _selectedPlayer;
        set
        {
            if (!SetProperty(ref _selectedPlayer, value)) return;

            if (value != null)
            {
                Name = value.Name;
                Gender = value.Gender;
                Status = value.Status;
            }

            OnPropertyChanged(nameof(IsEditing));
            OnPropertyChanged(nameof(FormTitle));
        }
    }

    public bool IsEditing => SelectedPlayer != null;
    public string FormTitle => IsEditing ? Strings.Players_EditTitle : Strings.Players_NewTitle;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public Gender Gender
    {
        get => _gender;
        set => SetProperty(ref _gender, value);
    }

    public PlayerStatus Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string Summary =>
        string.Format(Strings.Players_Summary, _allPlayers.Count,
            _allPlayers.Count(p => p.Gender == Gender.Female), _allPlayers.Count(p => p.Status == PlayerStatus.Injured));

    public override void Refresh()
    {
        int? selectedId = SelectedPlayer?.Id;
        _allPlayers = Service.GetPlayers();
        ApplyFilter();
        SelectedPlayer = Players.FirstOrDefault(p => p.Id == selectedId);
        OnPropertyChanged(nameof(Summary));
    }

    private void ApplyFilter()
    {
        string text = SearchText.Trim();
        var filtered = string.IsNullOrEmpty(text)
            ? _allPlayers
            : _allPlayers.Where(p =>
                p.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                p.TeamName.Contains(text, StringComparison.OrdinalIgnoreCase));

        Players.Clear();
        foreach (var player in filtered)
        {
            Players.Add(player);
        }
    }

    private void Add()
    {
        if (Show(Service.AddPlayer(Name, Gender, Status)))
        {
            string message = StatusMessage;
            SelectedPlayer = null;
            ClearForm();
            Refresh();
            StatusMessage = message;
        }
    }

    private void Save()
    {
        if (SelectedPlayer == null)
        {
            ShowError(Strings.Error_SelectPlayerToEdit);
            return;
        }

        if (Show(Service.UpdatePlayer(SelectedPlayer.Id, Name, Gender, Status)))
        {
            string message = StatusMessage;
            Refresh();
            StatusMessage = message;
        }
    }

    private void Delete()
    {
        if (SelectedPlayer == null)
        {
            ShowError(Strings.Error_SelectPlayerToDelete);
            return;
        }

        if (!Dialogs.Confirm(string.Format(Strings.Confirm_DeletePlayer, SelectedPlayer.Name))) return;

        if (Show(Service.DeletePlayer(SelectedPlayer.Id)))
        {
            string message = StatusMessage;
            SelectedPlayer = null;
            ClearForm();
            Refresh();
            StatusMessage = message;
        }
    }

    private void ClearForm()
    {
        SelectedPlayer = null;
        Name = string.Empty;
        Gender = Gender.Male;
        Status = PlayerStatus.Active;
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
    }
}
