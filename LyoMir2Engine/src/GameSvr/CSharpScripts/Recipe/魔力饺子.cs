using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/魔力饺子.txt
    /// Key：Recipe/魔力饺子
    /// </summary>
    public sealed class Recipe______6dee3014 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/魔力饺子")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("肉干"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("人参"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("魔力恢复药(大)"));

            registry.Recipes.Register(recipe);
        }
    }
}
