using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class SoundEffects : MonoBehaviourPunCallbacks
{
    public AudioClip jumpSound;
    public AudioClip playerKilledSound;
    public AudioClip surpriseBoxBreakSound;
    public AudioClip swipeSound;
    public AudioClip supriseDrop;

    public GameObject audioSourcePrefab;

    // שמונה מקורות במקביל, בלי הרחבה: אפקט קולי שנופל עדיף על הקצאת
    // זיכרון באמצע מירוץ. הבריכה משותפת לכל השחקנים על המסך הזה.
    [SerializeField] private int audioPoolSize = 8;

    // מרווח קטן מעל אורך הקליפ, כדי שההחזרה לא תחתוך את הזנב שלו.
    [SerializeField] private float releaseMargin = 0.1f;

    private void Start()
    {
        PoolManager.Instance.GetPool(audioSourcePrefab, audioPoolSize, false, audioPoolSize);
    }

    public void PlayJumpSound()
    {
        PlaySound(jumpSound);
    }

    public void PlayPlayerKilledSound()
    {
        PlaySound(playerKilledSound);
    }

    public void PlaySurpriseBoxBreakSound()
    {
        PlaySound(surpriseBoxBreakSound);
    }
    
    public void PlaySwipeSound()
    {
        PlaySound(swipeSound);
    }

    public void SupriseDropSound()
    {
        PlaySound(supriseDrop);
    }


    private void PlaySound(AudioClip sound)
    {
        if (photonView.IsMine)
        {
            if (sound == null) return;

            AudioSource audioSource = BorrowSource(sound, transform.position);
            if (audioSource == null) return;

            // Play the sound locally and sync it across the network
            audioSource.Play();

            // שני ארגומנטים, בהתאמה לחתימת המקבל. קודם נשלח שם בלבד, Photon
            // לא מצא מתודה מתאימה, ולכן צליל מרוחק לא נשמע בכלל.
            photonView.RPC("PlaySoundRPC", RpcTarget.Others, sound.name, transform.position);
        }
    }

    [PunRPC]
    private void PlaySoundRPC(string soundName, Vector3 position)
    {
        AudioClip sound = ResolveClip(soundName);
        if (sound == null)
        {
            Debug.LogWarning("SoundEffects: no clip named '" + soundName + "'.", this);
            return;
        }

        AudioSource audioSource = BorrowSource(sound, position);
        if (audioSource == null) return;

        // Calculate the distance between the player and the audio source position
        float distance = Vector3.Distance(transform.position, position);

        float maxAudibleDistance = 10f; // Adjust this value to fit your game's needs
        // Adjust the volume based on the distance
        audioSource.volume = Mathf.Lerp(1f, 0f, distance / maxAudibleDistance);

        // Play the sound locally
        audioSource.Play();
    }

    /// <summary>
    /// שאילת מקור צליל מהבריכה. מחזיר null כשכל השמונה תפוסים.
    /// ההחזרה קורית מעצמה בסוף הקליפ, במקום Destroy מושהה.
    /// </summary>
    private AudioSource BorrowSource(AudioClip sound, Vector3 position)
    {
        GameObject audioSourceObject =
            PoolManager.Instance.Spawn(audioSourcePrefab, position, Quaternion.identity, sound.length + releaseMargin);

        if (audioSourceObject == null) return null;

        AudioSource audioSource = audioSourceObject.GetComponent<AudioSource>();
        audioSource.clip = sound;
        return audioSource;
    }

    /// <summary>
    /// איתור הקליפ לפי שם מתוך השדות של הרכיב.
    ///
    /// קודם היה כאן Resources.Load בלבד, אבל אין אף קליפ בתיקיית Resources
    /// בפרויקט, ולכן הוא החזיר null וגם השורה sound.length זרקה. כל שחקן
    /// כבר נושא את חמשת הקליפים בשדות, ולכן זהו המקור הנכון.
    /// </summary>
    private AudioClip ResolveClip(string soundName)
    {
        if (jumpSound != null && jumpSound.name == soundName) return jumpSound;
        if (playerKilledSound != null && playerKilledSound.name == soundName) return playerKilledSound;
        if (surpriseBoxBreakSound != null && surpriseBoxBreakSound.name == soundName) return surpriseBoxBreakSound;
        if (swipeSound != null && swipeSound.name == soundName) return swipeSound;
        if (supriseDrop != null && supriseDrop.name == soundName) return supriseDrop;

        // גיבוי, למקרה שיוסיפו קליפים ל-Resources בעתיד.
        return Resources.Load<AudioClip>(soundName);
    }
}
