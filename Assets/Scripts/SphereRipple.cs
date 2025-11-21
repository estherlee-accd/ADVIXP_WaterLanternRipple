using UnityEngine;

public class SphereRipple : MonoBehaviour
{
    public ParticleSystem rippleParticles;
    private ParticleSystem.EmissionModule emission;
    private bool isRippling = false;
    void Start()
    {
        emission = rippleParticles.emission;
        emission.enabled = false; // start off

        rippleParticles.transform.position = transform.position;
    }

    // Update is called once per frame
    void Update()
    {
        if (isRippling)
            {
                emission.enabled = true;
                if (!rippleParticles.isPlaying) rippleParticles.Play();
            }
            else
            {
                emission.enabled = false;
            }
    }

    public void startRipple()
    {
        isRippling = true;
    }

    public void stopRipple()
    {
        isRippling = false;
    }


}
