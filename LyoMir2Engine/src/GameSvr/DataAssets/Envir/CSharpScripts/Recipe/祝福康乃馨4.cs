using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/祝福康乃馨4.txt
    /// Key：Recipe/祝福康乃馨4
    /// </summary>
    public sealed class Recipe______4_102860ef : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/祝福康乃馨4")
            {
                Amount = 1,
                Chance = 32,
                Gold = 2500,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福康乃馨3"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福油"));

            registry.Recipes.Register(recipe);
        }
    }
}
