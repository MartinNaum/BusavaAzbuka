using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public Sprite pcBackground;
    public Sprite mobileImage;

    private void Start()
    {
        Image image = GetComponent<Image>();
        if (image != null)
        {
            image.sprite = Screen.width < Screen.height && mobileImage != null ? mobileImage : pcBackground;
        }

        GameObject playButtonObject = GameObject.Find("PlayButton");
        if (playButtonObject != null && playButtonObject.TryGetComponent(out Button playButton))
        {
            playButton.onClick.RemoveListener(Play);
            playButton.onClick.AddListener(Play);
        }
    }

    public void Play()
    {
        SceneManager.LoadScene("PuzzleTable");
    }
}
