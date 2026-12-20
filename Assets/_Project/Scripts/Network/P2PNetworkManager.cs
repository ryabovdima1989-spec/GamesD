using System;
using UnityEngine;

namespace BoardGames.Network
{
    public enum P2PRole { None, Host, Client }
    public enum GameType { Chess, Checkers, Durak }

    public class P2PNetworkManager : MonoBehaviour
    {
        public static P2PNetworkManager Instance { get; private set; }

        public P2PRole Role { get; private set; } = P2PRole.None;
        public bool IsConnected { get; private set; } = false;
        public string Status { get; private set; } = "Офлайн";
        public string ServiceId = "com.gamesd.boardgames.nearby";

        public event Action<string> OnStatusChanged;
        public event Action<string> OnMessageReceived;
        public event Action OnConnected;
        public event Action OnDisconnected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void SetStatus(string msg)
        {
            Status = msg;
            OnStatusChanged?.Invoke(msg);
            Debug.Log($"[P2P] {msg}");
        }

        // Режим Хоста (Advertiser) — роздає гру по Bluetooth/Wi-Fi Direct
        public void StartHosting(string playerName = "GamesD_Host")
        {
            Role = P2PRole.Host;
            IsConnected = false;
            SetStatus("Очікування другого гравця поруч...");

#if UNITY_ANDROID && !UNITY_EDITOR
            RequestNearbyPermissions();
            // Виклик Android-плагіна Nearby Connections API: startAdvertising(playerName, ServiceId)
#endif
        }

        // Режим Клієнта (Discoverer) — шукає відкритий стіл поруч
        public void StartJoining(string playerName = "GamesD_Player")
        {
            Role = P2PRole.Client;
            IsConnected = false;
            SetStatus("Пошук гри поруч (Bluetooth)...");

#if UNITY_ANDROID && !UNITY_EDITOR
            RequestNearbyPermissions();
            // Виклик Android-плагіна Nearby Connections API: startDiscovery(ServiceId)
#endif
        }

        // Відправка ходу (наприклад, "CHESS:e2e4" або "DURAK:PLAY:0")
        public void SendMove(string payload)
        {
            if (!IsConnected)
            {
                Debug.LogWarning("[P2P] Немає активного з'єднання для відправки: " + payload);
                return;
            }

            Debug.Log($"[P2P SEND] {payload}");
#if UNITY_ANDROID && !UNITY_EDITOR
            // Відправка byte[] через Nearby Connections API sendPayload(...)
#endif
        }

        // Викликається Android-плагіном при отриманні повідомлення від суперника
        public void HandleIncomingMessage(string payload)
        {
            OnMessageReceived?.Invoke(payload);
        }

        public void HandleConnected()
        {
            IsConnected = true;
            SetStatus("З'єднано! Можна починати гру.");
            OnConnected?.Invoke();
        }

        public void Disconnect()
        {
            Role = P2PRole.None;
            IsConnected = false;
            SetStatus("Відключено");
            OnDisconnected?.Invoke();
        }

        private void RequestNearbyPermissions()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string[] perms = {
                "android.permission.BLUETOOTH_SCAN",
                "android.permission.BLUETOOTH_ADVERTISE",
                "android.permission.BLUETOOTH_CONNECT",
                "android.permission.ACCESS_FINE_LOCATION",
                "android.permission.NEARBY_WIFI_DEVICES"
            };
            foreach (var p in perms)
            {
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(p))
                    UnityEngine.Android.Permission.RequestUserPermission(p);
            }
#endif
        }
    
        // Властивість сумісності для MainMenuUI.cs (викликається без дужок)
        public bool IsBluetoothAvailable
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public void StartAdvertising(string playerName = "GamesD_Host")
        {
            StartHosting(playerName);
        }

        public void StartDiscovery(string playerName = "GamesD_Player")
        {
            StartJoining(playerName);
        }

        public void StartAdvertising(string playerName, object secondArg)
        {
            StartHosting(playerName);
        }
}
}