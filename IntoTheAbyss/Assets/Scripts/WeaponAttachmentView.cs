using System;
using System.Collections.Generic;
using UnityEngine;

// GDD 3.7: shows the fitted attachments on a weapon, hides the original parts they replace
// and moves the fire point to the tip of a barrel attachment.
public class WeaponAttachmentView : MonoBehaviour
{
    [Serializable]
    private class MountPoint
    {
        public AttachmentMount mount;

        // Blue axis = front of the weapon, green axis = top of the attachment. Its scale sizes the attachment.
        public Transform point;

        public List<GameObject> replacedParts = new List<GameObject>();
    }

    [SerializeField]
    private Transform _firePoint;

    [SerializeField]
    private List<MountPoint> _mountPoints = new List<MountPoint>();

    // The models lie on their side (top = +Z, front = +X), this stands them up with the front to +Z.
    private static readonly Quaternion _modelRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);

    private readonly List<AttachmentData> _shown = new List<AttachmentData>();
    private readonly List<GameObject> _spawnedModels = new List<GameObject>();

    private Vector3 _firePointStart;

    private void Awake()
    {
        _firePointStart = _firePoint.localPosition;
    }

    public void Show(List<AttachmentData> attachments)
    {
        if (IsAlreadyShown(attachments)) return;

        Clear();

        foreach (AttachmentData attachment in attachments)
        {
            _shown.Add(attachment);

            foreach (FittedPart part in attachment.fittedParts)
            {
                ShowPart(part);
            }
        }
    }

    private bool IsAlreadyShown(List<AttachmentData> attachments)
    {
        if (attachments.Count != _shown.Count) return false;

        foreach (AttachmentData attachment in attachments)
        {
            if (!_shown.Contains(attachment)) return false;
        }

        return true;
    }

    private void Clear()
    {
        foreach (GameObject spawnedModel in _spawnedModels)
        {
            Destroy(spawnedModel);
        }

        _spawnedModels.Clear();
        _shown.Clear();

        foreach (MountPoint mountPoint in _mountPoints)
        {
            SetPartsActive(mountPoint, true);
        }

        _firePoint.localPosition = _firePointStart;
    }

    private void ShowPart(FittedPart part)
    {
        MountPoint mountPoint = _mountPoints.Find(candidate => candidate.mount == part.mount);

        if (mountPoint == null)
        {
            Debug.LogWarning(name + ": no mount point for " + part.mount + ".");
            return;
        }

        Quaternion rotation = _modelRotation * Quaternion.AngleAxis(part.roll, Vector3.right);

        GameObject model = Instantiate(part.model, mountPoint.point);
        model.transform.localRotation = rotation;
        model.transform.localScale = Vector3.one;
        model.transform.localPosition = -(rotation * part.fitPoint);

        _spawnedModels.Add(model);

        SetPartsActive(mountPoint, false);

        if (part.mount == AttachmentMount.Muzzle)
        {
            MoveFirePoint(mountPoint.point, model.GetComponent<MeshFilter>().sharedMesh.bounds.max.x - part.fitPoint.x);
        }
    }

    private void MoveFirePoint(Transform muzzle, float length)
    {
        Vector3 tip = muzzle.TransformPoint(Vector3.forward * length);
        float distance = Vector3.Dot(tip - _firePoint.position, _firePoint.forward);

        _firePoint.position += _firePoint.forward * distance;
    }

    private void SetPartsActive(MountPoint mountPoint, bool isActive)
    {
        foreach (GameObject part in mountPoint.replacedParts)
        {
            part.SetActive(isActive);
        }
    }
}
