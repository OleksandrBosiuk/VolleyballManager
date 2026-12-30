using VolleyballManager.Core.Resources;
using System.Collections.ObjectModel;
using VolleyballManager.Core.Models;
using VolleyballManager.Core.Rules;
using VolleyballManager.Core.Services;
using VolleyballManager.Wpf.Services;

namespace VolleyballManager.Wpf.ViewModels;

/// <summary>"Teams" tab: create or delete a team and build its roster.</summary>
public class TeamsViewModel : ViewModelBase
{
    private TeamRow? _selectedTeam;
    private PlayerRow? _selectedMember;
    private PlayerRow? _selectedFreePlayer;
    private string _newTeamName = string.Empty;
    private string _jerseyNumber = string.Empty;

    public TeamsViewModel(IVolleyballService service, IDialogService dialogs) : base(service, dialogs)
    {
        AddTeamCommand = new RelayCommand(AddTeam);
        DeleteTeamCommand = new RelayCommand(DeleteTeam);
        AddToTeamCommand = new RelayCommand(AddToTeam);
        RemoveFromTeamCommand = new RelayCommand(RemoveFromTeam);
    }

    public ObservableCollection<TeamRow> Teams { get; } = new();
    public ObservableCollection<PlayerRow> Members { get; } = new();
    public ObservableCollection<PlayerRow> FreePlayers { get; } = new();

    public RelayCommand AddTeamCommand { get; }
    public RelayCommand DeleteTeamCommand { get; }
    public RelayCommand AddToTeamCommand { get; }
    public RelayCommand RemoveFromTeamCommand { get; }

    public string NewTeamName
    {
        get => _newTeamName;
        set => SetProperty(ref _newTeamName, value);
    }

    public TeamRow? SelectedTeam
    {
        get => _selectedTeam;
        set
        {
            if (SetProperty(ref _selectedTeam, value))
            {
                LoadMembers();
                OnPropertyChanged(nameof(HasSelectedTeam));
                OnPropertyChanged(nameof(TeamInfo));
            }
        }
    }

    public bool HasSelectedTeam => SelectedTeam != null;

    /// <summary>Hint: whether the team can take part in a tournament.</summary>
    public string TeamInfo
    {
        get
        {
            if (SelectedTeam == null) return Strings.Teams_SelectHint;

            int healthy = SelectedTeam.PlayerCount - SelectedTeam.InjuredCount;
            int healthyWomen = Members.Count(m => m.Gender == Gender.Female && m.Status == PlayerStatus.Active);
            bool ready = healthy >= VolleyRules.MinPlayersForTournament && healthyWomen >= VolleyRules.MinWomenForTournament;

            return string.Format(Strings.Teams_Info, SelectedTeam.PlayerCount, healthy, SelectedTeam.WomenCount) +
                   (ready
                       ? Strings.Teams_MeetsRequirements
                       : string.Format(Strings.Teams_Requirements, VolleyRules.MinPlayersForTournament, VolleyRules.MinWomenForTournament));
        }
    }

    public PlayerRow? SelectedMember
    {
        get => _selectedMember;
        set => SetProperty(ref _selectedMember, value);
    }

    public PlayerRow? SelectedFreePlayer
    {
        get => _selectedFreePlayer;
        set => SetProperty(ref _selectedFreePlayer, value);
    }

    public string JerseyNumber
    {
        get => _jerseyNumber;
        set => SetProperty(ref _jerseyNumber, value);
    }

    public override void Refresh()
    {
        int? selectedId = SelectedTeam?.Id;
        Teams.Clear();
        foreach (var team in Service.GetTeams())
        {
            Teams.Add(team);
        }

        // Assign the field directly so the roster reloads even for the same team.
        _selectedTeam = Teams.FirstOrDefault(t => t.Id == selectedId);
        OnPropertyChanged(nameof(SelectedTeam));
        OnPropertyChanged(nameof(HasSelectedTeam));
        LoadMembers();
        OnPropertyChanged(nameof(TeamInfo));
    }

    private void LoadMembers()
    {
        Members.Clear();
        FreePlayers.Clear();
        if (SelectedTeam == null) return;

        foreach (var player in Service.GetTeamPlayers(SelectedTeam.Id))
        {
            Members.Add(player);
        }

        foreach (var player in Service.GetPlayersWithoutTeam())
        {
            FreePlayers.Add(player);
        }

        JerseyNumber = SuggestJerseyNumber().ToString();
    }

    /// <summary>First free jersey number in the team, so it does not have to be typed.</summary>
    private int SuggestJerseyNumber()
    {
        var taken = Members.Where(m => m.JerseyNumber.HasValue).Select(m => m.JerseyNumber!.Value).ToHashSet();
        for (int n = VolleyRules.MinJerseyNumber; n <= VolleyRules.MaxJerseyNumber; n++)
        {
            if (!taken.Contains(n)) return n;
        }

        return VolleyRules.MinJerseyNumber;
    }

    private void AddTeam()
    {
        if (Show(Service.AddTeam(NewTeamName)))
        {
            string message = StatusMessage;
            string createdName = NewTeamName.Trim();
            NewTeamName = string.Empty;
            Refresh();
            SelectedTeam = Teams.FirstOrDefault(t => t.Name == createdName);
            StatusMessage = message;
        }
    }

    private void DeleteTeam()
    {
        if (SelectedTeam == null)
        {
            ShowError(Strings.Error_SelectTeamToDelete);
            return;
        }

        if (!Dialogs.Confirm(string.Format(Strings.Confirm_DeleteTeam, SelectedTeam.Name))) return;

        if (Show(Service.DeleteTeam(SelectedTeam.Id)))
        {
            string message = StatusMessage;
            SelectedTeam = null;
            Refresh();
            StatusMessage = message;
        }
    }

    private void AddToTeam()
    {
        if (SelectedTeam == null || SelectedFreePlayer == null)
        {
            ShowError(Strings.Error_SelectTeamAndPlayerToAdd);
            return;
        }

        if (!int.TryParse(JerseyNumber, out int number))
        {
            ShowError(Strings.Error_JerseyNumber);
            return;
        }

        if (Show(Service.AddPlayerToTeam(SelectedTeam.Id, SelectedFreePlayer.Id, number)))
        {
            string message = StatusMessage;
            Refresh();
            StatusMessage = message;
        }
    }

    private void RemoveFromTeam()
    {
        if (SelectedMember == null)
        {
            ShowError(Strings.Error_SelectPlayerToRemoveFromRoster);
            return;
        }

        if (Show(Service.RemovePlayerFromTeam(SelectedMember.Id)))
        {
            string message = StatusMessage;
            Refresh();
            StatusMessage = message;
        }
    }
}
