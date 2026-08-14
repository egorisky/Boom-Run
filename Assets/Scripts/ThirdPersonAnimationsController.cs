using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
// using Unity.Netcode;
using Photon.Pun;
using UnityEngine.VFX;
using UnityEngine.SceneManagement;

public class ThirdPersonAnimationsController : MonoBehaviour
{
    private Animator m_Animator;
    private ThirdPersonCharacterMove thirdPersonCharacterMove;



    void Awake()
    {
        thirdPersonCharacterMove = GetComponentInParent<ThirdPersonCharacterMove>();

        if (thirdPersonCharacterMove == null)
        {
            Debug.LogError("ThirdPersonCharacterMove is null");
        }
    }

    void Start()
    {
        m_Animator = this.gameObject.GetComponent<Animator>();
    }

    public void IdleAnimation()
    {
        m_Animator.SetBool("Run", false);
        m_Animator.SetBool("Falling", false);
    }

    public void RunAnimation()
    {
        m_Animator.SetBool("Run", true);
        m_Animator.SetBool("Falling", false);
    }

    [PunRPC]
    public void JumpAnimation()
    {
        m_Animator.SetTrigger("Jump");
        m_Animator.SetBool("Falling", true);
        m_Animator.SetBool("LeftWallRun", false);
    }
    
    [PunRPC]
    public void FrontTwistAnimation()
    {
        m_Animator.SetTrigger("FrontTwist");
    }

    public void FallingAnimation()
    {
        m_Animator.SetTrigger("Flip");
        m_Animator.SetBool("Run", false);
        m_Animator.SetBool("Falling", true);
    }


    public void SlideAnimation()
    {
        m_Animator.SetTrigger("Slide");
    }

    public void BananaFallingAnimation()
    {
        m_Animator.SetTrigger("BananaFalling");
    }
    

    public void LeftWallRunAnimation()
    {
        transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        m_Animator.SetBool("Run", false);
        m_Animator.SetBool("LeftWallRun", true);
    }
    public void RightWallRunAnimation()
    {

    }

    public void LeftWallRunExitAnimation()
    {
        m_Animator.SetBool("LeftWallRun", false);
        thirdPersonCharacterMove.Jump();
    }
}
