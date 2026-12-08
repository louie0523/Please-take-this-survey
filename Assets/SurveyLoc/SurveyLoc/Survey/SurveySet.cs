using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Survey/Set")]
public class SurveySet : ScriptableObject
{
    public List<SurveyQuestion> questions = new List<SurveyQuestion>();
}
