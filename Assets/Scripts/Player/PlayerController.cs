using UnityEngine;
using MisrPetroleum.Core;

namespace MisrPetroleum.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float BaseWalkSpeed = 6.5f;
        public float SprintMultiplier = 1.48f;
        public Vector2 JoystickInput;
        public bool IsSprinting;

        private CharacterController _cc;
        private Animator _anim;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _anim = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            Vector2 move = JoystickInput;
            if (move.sqrMagnitude < 0.01f)
            {
                move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            }
            if (move.sqrMagnitude > 1f) move.Normalize();

            float speed = BaseWalkSpeed;
            if (GameManager.Instance != null && GameManager.Instance.HasUpgrade("u_shoes")) speed *= 1.25f;
            if (IsSprinting || Input.GetKey(KeyCode.LeftShift)) speed *= SprintMultiplier;

            Vector3 dir = new Vector3(move.x, 0f, move.y);
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 12f);
            }

            Vector3 velocity = dir * speed + Vector3.down * 9.81f;
            _cc.Move(velocity * Time.deltaTime);

            if (_anim != null)
            {
                _anim.SetFloat("Speed", dir.magnitude * (IsSprinting ? 2f : 1f));
            }
        }
    }
}
