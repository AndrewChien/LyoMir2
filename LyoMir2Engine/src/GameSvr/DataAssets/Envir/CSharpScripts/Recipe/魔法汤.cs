using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/魔法汤.txt
    /// Key：Recipe/魔法汤
    /// </summary>
    public sealed class Recipe_____997c5da2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/魔法汤")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("肉干"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("人参"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("魔法药水"));

            registry.Recipes.Register(recipe);
        }
    }
}
