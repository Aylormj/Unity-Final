using UnityEngine;
using Photon.Pun;

public class Bullet : MonoBehaviourPun
{
    public float lifeTime = 2f;
    public int damage = 1;

    private void Start()
    {
        if (photonView.IsMine)
        {
            Invoke(nameof(DestroyBullet), lifeTime);
        }
    }

    void DestroyBullet()
    {
        if (photonView.IsMine)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }
}