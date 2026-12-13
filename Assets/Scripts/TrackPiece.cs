using UnityEngine;

/// <summary>Pistin parça türü: normal iskele, halatla kayma (zip) ya da vagon rayı.</summary>
public enum PieceKind { Normal, Zip, Cart }

/// <summary>Yolun tek bir parçası (düz iskele ya da kavşak). TrackGenerator doldurur.</summary>
public class TrackPiece : MonoBehaviour
{
    public int index;
    public bool isJunction;
    [Tooltip("-1 = sola dönüş, +1 = sağa dönüş (sadece kavşaklarda)")]
    public int turnDirection;
    public Vector3 center;
    public Vector3 entryDirection;
    public Vector3 exitDirection;
    [HideInInspector] public bool used;

    [Header("Özel bölümler")]
    public PieceKind kind = PieceKind.Normal;
    [Tooltip("Vagon bölümünün ilk parçasında bekleyen boş vagonlar")]
    public GameObject[] waitingCarts;
    [Tooltip("Bu parça bir vagon bölümüne aitse, bölümün ilk parçası")]
    public TrackPiece sectionStart;
}
