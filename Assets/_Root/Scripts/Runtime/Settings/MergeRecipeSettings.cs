using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Merge Recipes", fileName = "MergeRecipes")]
    public sealed class MergeRecipeSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Recipe
        {
            public BallTierSettings Ingredient;
            public BallTierSettings Result;
        }

        public List<Recipe> Recipes = new List<Recipe>();

        public bool TryGetResult(BallTierSettings ingredient, out BallTierSettings result)
        {
            foreach (var recipe in Recipes)
            {
                if (recipe != null && recipe.Ingredient == ingredient && recipe.Result != null)
                {
                    result = recipe.Result;
                    return true;
                }
            }
            result = null;
            return false;
        }
    }
}
