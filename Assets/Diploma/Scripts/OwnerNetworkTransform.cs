using Unity.Netcode;
using Unity.Netcode.Components;

namespace DiplomaVR
{
    public class OwnerNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative()
        {
            return false;
        }
    }
}
