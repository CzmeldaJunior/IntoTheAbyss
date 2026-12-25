using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class Weapon : MonoBehaviour
{
    [SerializeField]
    protected WeaponData _weaponData;
    [SerializeField]
    private AmmoManager _ammoManager;
    public Transform firePoint;
    public GameObject bulletHole;
    public TrailRenderer bulletTrail;
    public ParticleSystem impactParticle;

    public event Action<float> OnReloadProgress;
    public event Action OnNoAmmo;

    // GDD 6.1: the rounds in the magazine or its size changed.
    public event Action OnAmmoChanged;

    // GDD 3.8: the durability changed, or the weapon jammed or was unjammed.
    public event Action OnConditionChanged;


    private float bulletSpeed = 150f;
    private float _verticalSpreadCoeficent = 10f;

    // GDD 3.1: metres between an obstacle and the flash of a blocked muzzle.
    private const float BlockedFlashGap = 0.3f;

    private string _weaponName;
    protected float _damage;
    private float _reloadTime;
    private float _fireRate;
    private int _magazineSize;
    protected float _range;
    protected float _spread;

    // GDD 3.6: bloom
    private float _bloomPerShot;
    private float _maxBloom;
    private float _bloomRecoveryDelay;
    private float _bloomRecovery;

    // Spread added by shooting, as it was right after the last shot.
    private float _bloomAfterShot;
    private float _bloomRecoveryStart;

    // GDD 5.3: loudness of a shot, 1 for a normal weapon without a suppressor.
    private float _noiseLoudness = 1f;

    // GDD 3.7: multiplies the player's speed while this weapon is in hand.
    public float MoveSpeedMultiplier { get; private set; } = 1f;

    // GDD 3.7: length of the laser line in metres, 0 without a laser.
    private float _laserRange;

    // GDD 3.7: angle of the vision cone with the fitted flashlight in degrees, 0 without one.
    public float FlashlightConeAngle { get; private set; }

    private WeaponAttachmentView _attachmentView;

    // GDD 3.1: made at the first shot, then reused.
    private MuzzleFlash _muzzleFlash;

    // GDD 2.6: spread grows faster while the player is Exhausted.
    private PlayerStamina _stamina;

    // The inventory item this weapon was spawned from. Null for a weapon lying on the ground.
    private InventoryItem _item;

    public InventoryItem Item
    {
        get { return _item; }
    }

    public WeaponData Data
    {
        get { return _weaponData; }
    }

    public int MagazineSize
    {
        get { return _magazineSize; }
    }

    private AmmoType _ammoType;

    public int currentAmmo;

    // GDD 3.8
    public int Durability { get; private set; } = DurabilityData.Max;
    public bool IsJammed { get; private set; }
    public bool IsClearingJam { get; private set; }
    // 0..1 while the jam is being cleared.
    public float ClearJamProgress { get; private set; }

    public bool IsBroken
    {
        get { return Durability <= 0; }
    }

    public bool IsWorn
    {
        get { return _weaponData.IsWorn(Durability); }
    }

    bool _isReloading;
    float _fireTime;

    // GDD 2.8: the left hand follows the reload.
    public bool IsReloading
    {
        get { return _isReloading; }
    }

    // 0..1 while reloading.
    public float ReloadProgress { get; private set; }



    protected virtual void Awake()
    {
        _attachmentView = GetComponent<WeaponAttachmentView>();

        _weaponName = _weaponData.itemName;
        _damage = _weaponData.damage;
        _reloadTime = _weaponData.reloadTime;
        _fireRate = _weaponData.fireRate;
        _magazineSize = _weaponData.magazineSize;
        _range = _weaponData.range;
        _spread = _weaponData.spread;
        _ammoType = _weaponData.ammoType;

        _bloomPerShot = _weaponData.bloomPerShot;
        _maxBloom = Mathf.Max(0f, _weaponData.maxSpread - _weaponData.spread);
        _bloomRecoveryDelay = _weaponData.bloomRecoveryDelay;
        _bloomRecovery = _weaponData.bloomRecovery;

        _noiseLoudness = _weaponData.noiseLoudness;
    }

    // GDD 3.7: connects the weapon to its inventory item, which holds its ammo and attachments.
    public void SetItem(InventoryItem item)
    {
        _item = item;

        RefreshFromItem();
    }

    // Called again whenever the inventory changes.
    public void RefreshFromItem()
    {
        currentAmmo = _item.currentAmmo;
        Durability = _item.durability;
        IsJammed = _item.isJammed;

        _magazineSize = _item.GetMagazineSize();
        _reloadTime = _weaponData.reloadTime * (1f + _item.SumBonus(attachment => attachment.reloadTimeBonus));
        _range = _weaponData.range * (1f + _item.SumBonus(attachment => attachment.rangeBonus));

        // GDD 3.7: only the growth above the starting spread gets smaller.
        float maxBloom = Mathf.Max(0f, _weaponData.maxSpread - _weaponData.spread);
        _maxBloom = maxBloom * (1f + _item.SumBonus(attachment => attachment.maxSpreadBonus));
        _bloomPerShot = _weaponData.bloomPerShot * (1f + _item.SumBonus(attachment => attachment.bloomPerShotBonus));
        _bloomRecovery = _weaponData.bloomRecovery * (1f + _item.SumBonus(attachment => attachment.bloomRecoveryBonus));

        _noiseLoudness = _weaponData.noiseLoudness * (1f + _item.SumBonus(attachment => attachment.noiseBonus));
        MoveSpeedMultiplier = 1f + _item.SumBonus(attachment => attachment.moveSpeedBonus);
        _laserRange = _range * _item.SumBonus(attachment => attachment.laserLength);
        FlashlightConeAngle = _item.SumBonus(attachment => attachment.flashlightConeAngle);

        if (_attachmentView != null)
        {
            _attachmentView.Show(_item.attachments);
        }

        OnAmmoChanged?.Invoke();
        OnConditionChanged?.Invoke();
    }

    public void SetDurability(int durability)
    {
        Durability = durability;

        if (_item != null)
        {
            _item.durability = durability;
        }

        OnConditionChanged?.Invoke();
    }

    private void SetJammed(bool isJammed)
    {
        IsJammed = isJammed;

        if (_item != null)
        {
            _item.isJammed = isJammed;
        }

        OnConditionChanged?.Invoke();
    }

    // GDD 3.8: called once per shot. A jam only blocks the next shot, this one was already fired.
    private void ApplyWear()
    {
        DurabilityData durabilityData = _weaponData.durabilityData;

        if (durabilityData == null) return;

        if (Random.value < durabilityData.wearChance)
        {
            SetDurability(Mathf.Max(0, Durability - 1));
        }

        if (IsBroken) return;

        if (Random.value < durabilityData.GetJamChance(Durability))
        {
            SetJammed(true);
        }
    }

    private void SetCurrentAmmo(int ammo)
    {
        currentAmmo = ammo;

        if (_item != null)
        {
            _item.currentAmmo = ammo;
        }

        OnAmmoChanged?.Invoke();
    }

    // GDD 3.6: spread the next shot will have.
    public float CurrentSpread
    {
        get { return _spread + GetBloom(); }
    }

    public bool HasBloom
    {
        get { return GetBloom() > 0f; }
    }

    // Counted from time instead of in Update, so it also recovers while the weapon is put away.
    private float GetBloom()
    {
        float recoveryTime = Mathf.Max(0f, Time.time - _bloomRecoveryStart);

        return Mathf.Max(0f, _bloomAfterShot - recoveryTime * _bloomRecovery);
    }

    private void AddBloom()
    {
        _bloomAfterShot = Mathf.Min(GetBloom() + _bloomPerShot * GetBloomMultiplier(), _maxBloom);
        _bloomRecoveryStart = Time.time + _fireRate + _bloomRecoveryDelay;
    }

    // GDD 3.6, 3.8: being Exhausted and a worn weapon multiply each other.
    private float GetBloomMultiplier()
    {
        float multiplier = 1f;

        if (_stamina != null)
        {
            multiplier *= _stamina.BloomMultiplier;
        }

        if (IsWorn)
        {
            multiplier *= _weaponData.durabilityData.wornBloomMultiplier;
        }

        return multiplier;
    }

    private void OnEnable()
    {
        _ammoManager = GetComponentInParent<AmmoManager>();
        _stamina = GetComponentInParent<PlayerStamina>();
    }

    private void OnDisable()
    {
        _isReloading = false;

        // GDD 3.8: putting the weapon away stops the clearing, the jam stays.
        IsClearingJam = false;
        ClearJamProgress = 0f;
    }

    public void Shoot()
    {
        if (currentAmmo <= 0 || _isReloading || Time.time < _fireTime) return;
        if (IsBroken || IsJammed) return;

        _fireTime = Time.time + _fireRate;

        ShowMuzzleFlash();
        ShootingLogic();
        AddBloom();

        NoiseSystem.EmitSound(firePoint.position, _noiseLoudness);

        SetCurrentAmmo(currentAmmo - 1);
        ApplyWear();
    }

    public void Reload()
    {
        if (_isReloading || IsClearingJam || IsBroken) return;

        // GDD 3.8: this press only clears the jam, reloading needs another one.
        if (IsJammed)
        {
            StartCoroutine(ClearJamRoutine());
            return;
        }

        if (currentAmmo >= _magazineSize) return;

        if (_ammoManager.GetAmmo(_ammoType) <= 0)
        {
            OnNoAmmo?.Invoke();
            return;
        }

        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        _isReloading = true;
        ReloadProgress = 0f;

        float elapsed = 0;

        while (elapsed < _reloadTime)
        {
            elapsed += Time.deltaTime;

            ReloadProgress = Mathf.Clamp01(elapsed / _reloadTime);

            OnReloadProgress?.Invoke(elapsed / _reloadTime);

            yield return null;
        }

        int neededAmmo = _magazineSize - currentAmmo;

        int ammoRemoved = _ammoManager.RemoveAmmo(_ammoType, neededAmmo);

        SetCurrentAmmo(currentAmmo + ammoRemoved);

        _isReloading = false;

        OnReloadProgress?.Invoke(1f);
    }

    // GDD 3.8: takes as long as a reload, but adds no ammo.
    private IEnumerator ClearJamRoutine()
    {
        IsClearingJam = true;

        float elapsed = 0f;

        while (elapsed < _reloadTime)
        {
            elapsed += Time.deltaTime;

            ClearJamProgress = Mathf.Clamp01(elapsed / _reloadTime);

            yield return null;
        }

        IsClearingJam = false;
        ClearJamProgress = 0f;

        SetJammed(false);
    }

    protected virtual void ShootingLogic()
    {
        FireRay(GetSpreadDirection());
    }

    //nahodny smer strely v ramci spreadu (vertikalni spread je _verticalSpreadCoeficent-krat mensi)
    protected Vector3 GetSpreadDirection()
    {
        float spread = CurrentSpread;
        float spreadX = Random.Range(-spread, spread);
        float spreadY = Random.Range(-spread / _verticalSpreadCoeficent, spread / _verticalSpreadCoeficent);

        Vector3 direction = firePoint.forward + firePoint.right * spreadX + firePoint.up * spreadY;

        direction.Normalize();

        return direction;
    }

    //jeden hitscan paprsek: raycast, damage, trail a impact
    protected void FireRay(Vector3 direction)
    {
        Ray ray = new Ray(firePoint.position, direction);
        RaycastHit hit;

        Vector3 endPoint;

        bool hasHit = IsMuzzleBlocked(out Vector3 bodyPoint, out hit);

        if (hasHit)
        {
            //hlaven je ve zdi nebo za ni: strela zasahne prekazku pred hlavni
            ray = new Ray(bodyPoint, firePoint.forward);
        }
        else
        {
            hasHit = Physics.Raycast(ray, out hit, _range, ~0, QueryTriggerInteraction.Ignore);
        }

        if (hasHit)
        {
            Debug.Log("Hit" + hit.collider.name);

            // GDD 5.4: the Brute's colliders sit on its limbs, below the object that takes the damage.
            IDamageable damageTarget = hit.collider.GetComponentInParent<IDamageable>();

            if (damageTarget != null)
            {
                damageTarget.TakeDamage(_damage);
            }

            //debug vizulizace
            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.red, 5f);

            endPoint = hit.point;

            // GDD 5.5
            EnemyBase hitEnemy = hit.collider.GetComponentInParent<EnemyBase>();

            if (hitEnemy != null)
            {
                hitEnemy.ShowBulletHit(hit.point, ray.direction, _damage);
            }
        }
        else
        {
            Debug.DrawRay(ray.origin, ray.direction * _range, Color.green, 5f);

            endPoint = ray.origin + ray.direction * _range;
        }

        TrailRenderer trail = Instantiate(bulletTrail, ray.origin, Quaternion.identity);
        StartCoroutine(SpawnBulletTrail(trail, endPoint, hit));
    }

    //GDD 3.1: zjisti, zda je neco mezi telem hrace a hlavni (dlouha zbran muze procnivat skrz zed)
    //bodyPoint lezi uvnitr collideru hrace, takze raycast vlastniho hrace nezasahne
    private bool IsMuzzleBlocked(out Vector3 bodyPoint, out RaycastHit hit)
    {
        Vector3 bodyToMuzzle = firePoint.position - _ammoManager.transform.position;
        float muzzleDistance = Vector3.Dot(bodyToMuzzle, firePoint.forward);

        bodyPoint = firePoint.position - firePoint.forward * muzzleDistance;

        return Physics.Raycast(bodyPoint, firePoint.forward, out hit, muzzleDistance, ~0, QueryTriggerInteraction.Ignore);
    }

    // GDD 3.1: one flash per shot, also for shotguns.
    private void ShowMuzzleFlash()
    {
        if (_weaponData.muzzleFlash == null) return;

        if (_muzzleFlash == null)
        {
            _muzzleFlash = Instantiate(_weaponData.muzzleFlash, firePoint);
        }

        Vector3 position = firePoint.position;

        if (IsMuzzleBlocked(out Vector3 bodyPoint, out RaycastHit hit))
        {
            // In front of the obstacle, but never behind the player.
            position = bodyPoint + firePoint.forward * Mathf.Max(0f, hit.distance - BlockedFlashGap);
        }

        _muzzleFlash.Play(position, firePoint.rotation, _noiseLoudness);
    }

    // GDD 3.7: where the laser line goes. False when the weapon has no laser or its muzzle is blocked.
    public bool TryGetLaserLine(out Vector3 start, out Vector3 end)
    {
        start = firePoint.position;
        end = start;

        if (_laserRange <= 0f) return false;
        if (IsMuzzleBlocked(out _, out _)) return false;

        if (Physics.Raycast(start, firePoint.forward, out RaycastHit hit, _laserRange, ~0, QueryTriggerInteraction.Ignore))
        {
            end = hit.point;
        }
        else
        {
            end = start + firePoint.forward * _laserRange;
        }

        return true;
    }

    private IEnumerator SpawnBulletTrail(TrailRenderer trail, Vector3 endPoint, RaycastHit hit)
    {
        Vector3 startPosition = trail.transform.position;
        float distance = Vector3.Distance(startPosition, endPoint);
        float traveled = 0f;

        while (traveled < distance)
        {
            float frame = bulletSpeed * Time.deltaTime;
            traveled += frame;

            trail.transform.position = Vector3.Lerp(startPosition, endPoint, traveled / distance);

            yield return null;
        }

        trail.transform.position = endPoint;

        if (hit.collider != null)
        {
            // GDD 3.1: no bullet hole on enemies and players.
            if (hit.collider.GetComponentInParent<IDamageable>() == null)
            {
                SpawnBulletHole(hit);
            }

            // GDD 5.5: enemies bleed instead.
            EnemyBase hitEnemy = hit.collider.GetComponentInParent<EnemyBase>();

            if (hitEnemy == null || !hitEnemy.Bleeds)
            {
                ParticleSystem impactParticles = Instantiate(impactParticle, hit.point - new Vector3(0, 0, 0.01f), Quaternion.LookRotation(hit.normal));

                impactParticles.Play();

                Destroy(impactParticles.gameObject, 3f);
            }
        }
            Destroy(trail.gameObject, 2f);
        
    }

    // GDD 3.1: a flat decal facing away from the surface, turned and sized a bit differently for every shot.
    private void SpawnBulletHole(RaycastHit hit)
    {
        Quaternion roll = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        Quaternion rotation = Quaternion.LookRotation(-hit.normal) * roll;

        GameObject hole = Instantiate(bulletHole, hit.point + hit.normal * 0.01f, rotation);
        hole.transform.localScale *= Random.Range(0.85f, 1.15f);

        Destroy(hole, 10f);
    }
}
