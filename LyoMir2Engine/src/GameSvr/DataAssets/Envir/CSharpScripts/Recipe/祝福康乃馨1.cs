using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/祝福康乃馨1.txt
    /// Key：Recipe/祝福康乃馨1
    /// </summary>
    public sealed class Recipe______1_218c29c4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/祝福康乃馨1")
            {
                Amount = 1,
                Chance = 56,
                Gold = 1000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("幸运康乃馨"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福油"));

            registry.Recipes.Register(recipe);
        }
    }
}
