
using UnityEngine;

namespace DiplomaVR
{
    public class ClassroomSpawnPoint : MonoBehaviour
    {
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(transform.position, 0.15f);
            Gizmos.DrawRay(
                transform.position,
                transform.forward * 0.7f
            );
        }
    }
}
