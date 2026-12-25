using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// GDD 1.1, 1.2: one run in the level. Opens an extraction zone, counts players out, saves what they keep
// and goes back to the stash once everyone is out or dead.
public class RunManager : MonoBehaviour
{
    [SerializeField]
    private ExtractionData _data;
    // Only for the size of the stash.
    [SerializeField]
    private CharacterOptionsData _characterOptions;
    [SerializeField]
    private InputManager _inputManager;
    [SerializeField]
    private RunUI _ui;

    // Every place where the zone can be.
    [SerializeField]
    private ExtractionZone[] _spots;

    [SerializeField]
    private string _stashScene = "Stash";

    private readonly List<RunPlayer> _players = new List<RunPlayer>();

    private ExtractionZone _zone;

    // The first player is out and the time of the other one is running.
    private bool _isPartnerTimeRunning;
    private float _partnerTimeLeft;

    private bool _hasEnded;
    private float _resultTimeLeft;
    private bool _isLeaving;

    private void Awake()
    {
        foreach (ExtractionZone spot in _spots)
        {
            spot.Close();
        }

        _zone = _spots[Random.Range(0, _spots.Length)];
        _zone.Open(_data.zoneRadius);
    }

    // Before Start of InputManager, which spawns the players.
    private void OnEnable()
    {
        _inputManager.OnPlayerSpawned += AddPlayer;
    }

    private void OnDisable()
    {
        _inputManager.OnPlayerSpawned -= AddPlayer;

        foreach (RunPlayer runPlayer in _players)
        {
            if (runPlayer.player != null)
            {
                runPlayer.player.OnDied -= runPlayer.onDied;
            }
        }
    }

    private void AddPlayer(int index, PlayerInput player, SessionPlayer session)
    {
        RunPlayer runPlayer = new RunPlayer(index, player, session);

        runPlayer.onDied = () => LosePlayer(runPlayer);
        player.OnDied += runPlayer.onDied;

        _players.Add(runPlayer);

        // GDD 1.2: what the player brought is at risk from now on, so quitting is the same as dying.
        if (session != null)
        {
            // GDD 3.2: the ammo taken from the stash is saved together with the empty loadout.
            player.GetComponent<InventoryManager>().FillMagazines(session.character.stash);

            SaveLoadout(session.character, new List<SavedItem>(), new List<SavedItem>());
        }
    }

    private void Update()
    {
        if (_isLeaving || _players.Count == 0) return;

        if (_hasEnded)
        {
            UpdateResult();

            return;
        }

        foreach (RunPlayer runPlayer in _players)
        {
            if (runPlayer.state == RunState.Playing)
            {
                UpdateZone(runPlayer);
            }
        }

        UpdatePartnerTime();

        if (!IsAnyonePlaying())
        {
            EndRun();
        }
    }

    // Leaving the zone starts the countdown again from the beginning.
    private void UpdateZone(RunPlayer runPlayer)
    {
        if (!_zone.Contains(runPlayer.player.transform.position))
        {
            runPlayer.timeInZone = 0f;
            runPlayer.player.Hud.HideExtraction();

            return;
        }

        runPlayer.timeInZone += Time.deltaTime;
        runPlayer.player.Hud.ShowExtraction(runPlayer.timeInZone, _data.extractTime);

        if (runPlayer.timeInZone >= _data.extractTime)
        {
            ExtractPlayer(runPlayer);
        }
    }

    private void ExtractPlayer(RunPlayer runPlayer)
    {
        runPlayer.state = RunState.Extracted;

        // GDD 3.8: saved items have no jam, so extracting clears it.
        if (runPlayer.session != null)
        {
            InventoryManager inventory = runPlayer.player.GetComponent<InventoryManager>();

            // GDD 3.2
            inventory.UnloadWeapons(runPlayer.session.character.stash, _characterOptions.stashSize);

            SaveLoadout(
                runPlayer.session.character,
                SavedItem.FromItems(inventory.weaponSlots),
                SavedItem.FromItems(inventory.inventory));
        }

        Destroy(runPlayer.player.gameObject);

        if (!_isPartnerTimeRunning)
        {
            _isPartnerTimeRunning = true;
            _partnerTimeLeft = _data.partnerTime;
        }
    }

    // The saved loadout is already empty, so there is nothing to save. PlayerInput removes a player who died.
    private void LosePlayer(RunPlayer runPlayer)
    {
        if (runPlayer.state != RunState.Playing) return;

        runPlayer.state = RunState.Lost;
    }

    private void UpdatePartnerTime()
    {
        if (!_isPartnerTimeRunning || !IsAnyonePlaying())
        {
            _ui.HidePartnerTime();

            return;
        }

        _partnerTimeLeft -= Time.deltaTime;
        _ui.ShowPartnerTime(_partnerTimeLeft);

        if (_partnerTimeLeft > 0f) return;

        foreach (RunPlayer runPlayer in _players)
        {
            // Whoever is in the zone may finish their countdown. Leaving it sets the time in the zone to 0.
            if (runPlayer.state == RunState.Playing && runPlayer.timeInZone <= 0f)
            {
                LosePlayer(runPlayer);
                Destroy(runPlayer.player.gameObject);
            }
        }
    }

    private bool IsAnyonePlaying()
    {
        foreach (RunPlayer runPlayer in _players)
        {
            if (runPlayer.state == RunState.Playing) return true;
        }

        return false;
    }

    private void EndRun()
    {
        _hasEnded = true;
        _resultTimeLeft = _data.resultTime;

        _ui.HidePartnerTime();
        _ui.ShowResult(_players);
    }

    private void UpdateResult()
    {
        _resultTimeLeft -= Time.deltaTime;

        if (_resultTimeLeft > 0f) return;

        _isLeaving = true;

        // The level was opened directly in Unity: there is no stash to go to, so it starts again.
        if (IsTestRun())
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        else
        {
            SceneManager.LoadScene(_stashScene);
        }
    }

    private bool IsTestRun()
    {
        for (int i = 0; i < GameSession.MaxPlayers; i++)
        {
            if (GameSession.GetPlayer(i) != null) return false;
        }

        return true;
    }

    private static void SaveLoadout(CharacterData character, List<SavedItem> weapons, List<SavedItem> backpack)
    {
        character.loadoutWeapons = weapons;
        character.loadoutBackpack = backpack;

        CharacterStorage.Save(character);
    }
}
