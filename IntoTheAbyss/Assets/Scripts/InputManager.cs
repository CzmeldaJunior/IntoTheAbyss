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
