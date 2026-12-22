using UnityEngine;

public class SimpleSound : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip sound;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            audioSource.PlayOneShot(sound);
        }
    }
}