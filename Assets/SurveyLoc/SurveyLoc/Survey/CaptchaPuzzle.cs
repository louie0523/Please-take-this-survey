using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Survey/Captcha Puzzle")]
public class CaptchaPuzzle : ScriptableObject
{
    public string promptKey = "captcha.p"; //CaptchaScreen에서 통일 쓰면 무시됨

    [Header("한장 쪼개기 (넣으면 이걸로 함)")]
    public Sprite whole;                        //큰 사진 한장 → 3x3로 잘림
    [Tooltip("정답 칸. 0 1 2 / 3 4 5 / 6 7 8 (왼쪽 위부터)")]
    public bool[] answerCells = new bool[9];

    [Header("여러장 섞기 (whole 비었을때)")]
    public List<Sprite> targets = new List<Sprite>(); //골라야 되는 사진
    public List<Sprite> others = new List<Sprite>();  //아닌 사진
    public int minTargets = 2;
    public int maxTargets = 4;

    public bool IsSplit => whole != null;

    void OnValidate()
    {
        if (answerCells == null || answerCells.Length != 9) System.Array.Resize(ref answerCells, 9);
    }
}