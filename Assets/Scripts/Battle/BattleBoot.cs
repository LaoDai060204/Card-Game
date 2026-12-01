using UnityEngine;
using UnityEngine.SceneManagement;

namespace Battle
{
    public sealed class BattleBoot : MonoBehaviour
    {
        [SerializeField] private string menuScene = "Main";

        private void Start()
        {
            SceneManager.LoadSceneAsync(menuScene);
        }
    }
}
