using UnityEngine;
using MisrPetroleum.Player;

namespace MisrPetroleum.Core
{
    public class RuntimeBootstrap : MonoBehaviour
    {
        private void Start()
        {
            if (GameManager.Instance == null)
            {
                var gm = new GameObject("GameManager");
                gm.AddComponent<GameManager>();
            }

            // Ground forecourt
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "ConcreteForecourt";
            ground.transform.localScale = new Vector3(8f, 1f, 6f);
            ground.GetComponent<Renderer>().material.color = new Color(0.58f, 0.62f, 0.67f);

            // Player (Loads real rigged 3D model from Resources/Models/worker_player if added!)
            GameObject playerPrefab = Resources.Load<GameObject>("Models/worker_player");
            GameObject player = playerPrefab != null ? Instantiate(playerPrefab) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "StationAttendant";
            player.transform.position = new Vector3(-4f, 1.1f, 4f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.9f; cc.radius = 0.4f;
            player.AddComponent<PlayerController>();

            // Camera Follow
            if (Camera.main != null)
            {
                var follow = Camera.main.gameObject.AddComponent<StationCameraFollow>();
                follow.Target = player.transform;
            }
        }
    }
}
