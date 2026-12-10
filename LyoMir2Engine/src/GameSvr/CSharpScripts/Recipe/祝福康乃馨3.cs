using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/祝福康乃馨3.txt
    /// Key：Recipe/祝福康乃馨3
    /// </summary>
    public sealed class Recipe______3_e7c58359 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/祝福康乃馨3")
            {
                Amount = 1,
                Chance = 40,
                Gold = 2000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福康乃馨2"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福油"));

            registry.Recipes.Register(recipe);
        }
    }
}
