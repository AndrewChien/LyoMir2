using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/体力饺子.txt
    /// Key：Recipe/体力饺子
    /// </summary>
    public sealed class Recipe______8e6155fd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/体力饺子")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("肉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("人参"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("体力恢复药(大)"));

            registry.Recipes.Register(recipe);
        }
    }
}
