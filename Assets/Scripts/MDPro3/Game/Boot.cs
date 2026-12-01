using MDPro3.CoreDuel;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace MDPro3
{
    public sealed class Boot : MonoBehaviour
    {
        [SerializeField] private CoreDuelScreen terminal;

        private void Awake()
        {
            if (GetComponent<EventSystem>() == null)
                gameObject.AddComponent<EventSystem>();
            if (GetComponent<InputSystemUIInputModule>() == null)
                gameObject.AddComponent<InputSystemUIInputModule>();

            Instantiate(terminal);
        }
    }
}
