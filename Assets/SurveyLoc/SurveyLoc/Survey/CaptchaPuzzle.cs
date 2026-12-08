using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Survey/Captcha Puzzle")]
public class CaptchaPuzzle : ScriptableObject
{
    public string promptKey = "captcha.p_eyes";
    public List<Sprite> targets = new List<Sprite>(); //골라야 되는 사진
    public List<Sprite> others = new List<Sprite>();  //아닌 사진
    public int minTargets = 2;
    public int maxTargets = 4;
}
