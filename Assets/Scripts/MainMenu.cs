using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void PlayGame()
    {
        // Carga la escena del juego (asegúrate de agregarla en Build Settings)
        SceneManager.LoadScene("GameScene");
    }

    public void OpenOptions()
    {
        Debug.Log("Abrir Opciones (pendiente implementar)");
        // Aquí puedes abrir un panel con configuraciones
    }

    public void QuitGame()
    {
        // Salir del juego
        Debug.Log("Salir del juego");
        Application.Quit();
    }
}
