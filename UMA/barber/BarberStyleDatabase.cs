using UnityEngine;
using UMA;
using System.Collections.Generic;

namespace uMMORPG
{
    [CreateAssetMenu(
        fileName = "BarberStyleDatabase",
        menuName = "GameZero/UMA/Barber Style Database"
    )]
    public class BarberStyleDatabase : ScriptableObject
    {
        [Header("Male Styles")]
        public List<UMATextRecipe> maleHairStyles;
        public List<UMATextRecipe> maleBeardStyles;
        public List<UMATextRecipe> maleEyebrowStyles;
        public List<UMATextRecipe> maleTattooStyles;

        // (Optional) future-proofing
        //[Header("Female Styles")]
        //public List<UMATextRecipe> femaleHairStyles;
    }
}