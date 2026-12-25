using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InputManager : MonoBehaviour
{
    [SerializeField]
    private GameObject _playerPrefab1;
    [SerializeField]
    private GameObject _playerPrefab2;
    [SerializeField]
    private Transform[] _spawnPoints;

    private bool _wasdConn = false;
    //private bool _arrowsConn = false;

    private List<Gamepad> _joinedGamepads = new List<Gamepad>();

    private int _maxPlayers = 2;
    private int _connectedPlayers = 0;

    // GDD 6.6
    [SerializeField]
    private CharacterOptionsData _characterOptions;

    // GDD 6.7: to read the saved loadout.
    [SerializeField]
    private ItemDatabase _itemDatabase;

    // GDD 2.1: players who come from the character creator are already joined.
    private void Start()
    {
        for (int i = 0; i < GameSession.MaxPlayers; i++)
        {
            SessionPlayer sessionPlayer = GameSession.GetPlayer(i);

            if (sessionPlayer == null) continue;

            // The gamepad was unplugged on the way here.
            if (!sessionPlayer.device.added) continue;

            SpawnSessionPlayer(i, sessionPlayer);

            // Nobody else can join during the run.
            _connectedPlayers = _maxPlayers;
        }
    }

    private void SpawnSessionPlayer(int index, SessionPlayer sessionPlayer)
    {
        GameObject prefab = _playerPrefab1;

        if (index == 1)
        {
            prefab = _playerPrefab2;
        }

        var player = UnityEngine.InputSystem.PlayerInput.Instantiate(prefab, playerIndex: index, controlScheme: sessionPlayer.ControlScheme, pairWithDevice: sessionPlayer.device);

        if (_spawnPoints.Length > index)
        {
            player.transform.position = _spawnPoints[index].position;
        }

        PlayerAppearance appearance = player.GetComponentInChildren<PlayerAppearance>();
        appearance.SetHoodieColor(sessionPlayer.character.HoodieColor);
        appearance.SetTrousersColor(sessionPlayer.character.TrousersColor);
        appearance.SetSkinColor(_characterOptions.GetSkinTone(sessionPlayer.character.skinTone));

        // GDD 6.7: copies of the saved items, so the run does not change the save.
        player.GetComponent<InventoryManager>().SetLoadout(
            CreateItems(sessionPlayer.character.loadoutWeapons),
            CreateItems(sessionPlayer.character.loadoutBackpack));
    }

    private List<InventoryItem> CreateItems(List<SavedItem> savedItems)
    {
        List<InventoryItem> items = new List<InventoryItem>();

        foreach (SavedItem savedItem in savedItems)
        {
            InventoryItem item = savedItem.ToItem(_itemDatabase);

            if (item != null)
            {
                items.Add(item);
            }
        }

        return items;
    }

    private void Update()
    {
        if (_connectedPlayers >= _maxPlayers) return;

        if(!_wasdConn && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            var prefab = _playerPrefab1;
            if (_connectedPlayers == 0)
            {
                prefab = _playerPrefab1;
            }
            else
            {
                prefab = _playerPrefab2;
            }

            var player = UnityEngine.InputSystem.PlayerInput.Instantiate(prefab, controlScheme: "WASD", pairWithDevice: Keyboard.current);

            if(_spawnPoints.Length > _connectedPlayers)
            {
                player.transform.position = _spawnPoints[_connectedPlayers].position;
            }

            _wasdConn = true;
            _connectedPlayers++;

        }

        foreach (var gamepad in Gamepad.all)
        {

            var prefab = _playerPrefab1;
            if (_connectedPlayers == 0)
            {
                prefab = _playerPrefab1;
            }
            else
            {
                prefab = _playerPrefab2;
            }

            if (!_joinedGamepads.Contains(gamepad) && _connectedPlayers < 2 && gamepad.buttonSouth.wasPressedThisFrame)
            {
                var player = UnityEngine.InputSystem.PlayerInput.Instantiate(prefab, controlScheme: "Gamepad",pairWithDevice: gamepad);

                if (_spawnPoints.Length > _connectedPlayers)
                {
                    player.transform.position = _spawnPoints[_connectedPlayers].position;
                }

                _joinedGamepads.Add(gamepad);
                _connectedPlayers++;
            }
        }
    }
}
