using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Hidden legendary weapon upgrade placed in secret alcoves; equips high-damage strike power to cleave armored monsters.
    /// </summary>
    public class SecretWeaponPickup : MonoBehaviour
    {
        [SerializeField] private string weaponTitle = "ALEV KILICI";
        [SerializeField] private int weaponDamage = 8;

        private Vector3 _basePos;
        private bool _collected;

        private void Awake()
        {
            _basePos = transform.position;
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        public void Configure(string title, int damage)
        {
            weaponTitle = string.IsNullOrEmpty(title) ? "RÜNLÜ KILIÇ" : title;
            weaponDamage = Mathf.Max(6, damage);
        }

        private void Update()
        {
            if (_collected) return;
            transform.Rotate(0f, 88f * Time.deltaTime, 0f, Space.World);
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 2.8f) * 0.14f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;

            var pc = other.GetComponentInParent<ParkourPlayerController>();
            var loop = FindAnyObjectByType<GameLoop>();
            if (pc == null || loop == null || loop.State != RunState.Running) return;

            _collected = true;
            pc.EquipSecretWeapon(weaponTitle, weaponDamage);
            loop.CollectSecretWeapon(weaponTitle, transform.position);
            gameObject.SetActive(false);
        }
    }
}
