package com.studio.boardgames.trio

import android.app.Activity
import android.util.Base64
import com.google.android.gms.nearby.Nearby
import com.google.android.gms.nearby.connection.*
import com.unity3d.player.UnityPlayer

class NearbyBridge(private val activity: Activity) {

    private val serviceId = "com.studio.boardgames.trio.P2P"
    private val strategy = Strategy.P2P_STAR
    private val connectionsClient: ConnectionsClient = Nearby.getConnectionsClient(activity)
    private var unityGameObject: String = "P2PNetworkManager"

    fun setCallbackObject(gameObjectName: String) {
        unityGameObject = gameObjectName
    }

    private fun notifyUnity(method: String, message: String) {
        UnityPlayer.UnitySendMessage(unityGameObject, method, message)
    }

    // 1. Хост створює кімнату та чекає на гравців
    fun startAdvertising(playerName: String) {
        val options = AdvertisingOptions.Builder()
            .setStrategy(strategy)
            .build()

        connectionsClient.startAdvertising(
            playerName,
            serviceId,
            connectionLifecycleCallback,
            options
        ).addOnSuccessListener {
            notifyUnity("OnNativeLog", "Advertising started: $playerName")
        }.addOnFailureListener { e ->
            notifyUnity("OnNativeError", "Advertising failed: ${e.message}")
        }
    }

    // 2. Клієнт шукає кімнати поблизу
    fun startDiscovery() {
        val options = DiscoveryOptions.Builder()
            .setStrategy(strategy)
            .build()

        connectionsClient.startDiscovery(
            serviceId,
            endpointDiscoveryCallback,
            options
        ).addOnSuccessListener {
            notifyUnity("OnNativeLog", "Discovery started")
        }.addOnFailureListener { e ->
            notifyUnity("OnNativeError", "Discovery failed: ${e.message}")
        }
    }

    // 3. Запит на підключення до знайденого хоста
    fun requestConnection(localName: String, endpointId: String) {
        connectionsClient.requestConnection(
            localName,
            endpointId,
            connectionLifecycleCallback
        ).addOnSuccessListener {
            notifyUnity("OnNativeLog", "Connection requested: $endpointId")
        }.addOnFailureListener { e ->
            notifyUnity("OnNativeError", "Request failed: ${e.message}")
        }
    }

    // 4. Прийняти вхідне з'єднання
    fun acceptConnection(endpointId: String) {
        connectionsClient.acceptConnection(endpointId, payloadCallback)
            .addOnFailureListener { e ->
                notifyUnity("OnNativeError", "Accept failed: ${e.message}")
            }
    }

    // 5. Надіслати масив байтів (наприклад, JSON-хід або стан гри)
    fun sendBytes(endpointId: String, data: ByteArray) {
        val payload = Payload.fromBytes(data)
        connectionsClient.sendPayload(endpointId, payload)
            .addOnFailureListener { e ->
                notifyUnity("OnNativeError", "Send failed: ${e.message}")
            }
    }

    // 6. Зупинити пошук, рекламу та всі з'єднання
    fun stopAll() {
        connectionsClient.stopAdvertising()
        connectionsClient.stopDiscovery()
        connectionsClient.stopAllEndpoints()
        notifyUnity("OnNativeLog", "Nearby stopped")
    }

    private val endpointDiscoveryCallback = object : EndpointDiscoveryCallback() {
        override fun onEndpointFound(endpointId: String, info: DiscoveredEndpointInfo) {
            // Формат: "endpointId|endpointName"
            notifyUnity("OnEndpointFoundNative", "$endpointId|${info.endpointName}")
        }

        override fun onEndpointLost(endpointId: String) {
            notifyUnity("OnEndpointLostNative", endpointId)
        }
    }

    private val connectionLifecycleCallback = object : ConnectionLifecycleCallback() {
        override fun onConnectionInitiated(endpointId: String, info: ConnectionInfo) {
            // Для офлайн-гри між друзями можна приймати автоматично або показати підтвердження
            acceptConnection(endpointId)
            notifyUnity("OnConnectionInitiatedNative", "$endpointId|${info.endpointName}")
        }

        override fun onConnectionResult(endpointId: String, result: ConnectionResolution) {
            if (result.status.isSuccess) {
                connectionsClient.stopDiscovery()
                notifyUnity("OnConnectedNative", endpointId)
            } else {
                notifyUnity("OnNativeError", "Connection failed: ${result.status.statusCode}")
            }
        }

        override fun onDisconnected(endpointId: String) {
            notifyUnity("OnDisconnectedNative", endpointId)
        }
    }

    private val payloadCallback = object : PayloadCallback() {
        override fun onPayloadReceived(endpointId: String, payload: Payload) {
            if (payload.type == Payload.Type.BYTES) {
                val bytes = payload.asBytes() ?: return
                val base64 = Base64.encodeToString(bytes, Base64.NO_WRAP)
                notifyUnity("OnPayloadReceivedNative", "$endpointId|$base64")
            }
        }

        override fun onPayloadTransferUpdate(endpointId: String, update: PayloadTransferUpdate) {
            // Необов'язково для коротких повідомлень BYTES
        }
    }
}