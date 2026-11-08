using UnityEngine;
using System;
namespace LuckyNumber
{
    [Serializable]
    public class KeyContainerEntry
    {
        public int containerId;
        public string containerName;
        public string roomId;
    }
    [CreateAssetMenu(fileName = "KeyContainerSet", menuName = "Lucky Number/Omens/Key Container Set")]

    public class KeyContainerSet : ScriptableObject
    {
        [SerializeField]
        private KeyContainerEntry[] containers = new KeyContainerEntry[12];
        public KeyContainerEntry[] Containers => containers;
    }

}
