using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/黑色铁矿石.txt
    /// Key：Recipe/黑色铁矿石
    /// </summary>
    public sealed class Recipe_______ca809df5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/黑色铁矿石")
            {
                Amount = 1,
                Chance = 100,
                Gold = 50,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("紫水晶矿", count: 4));

            registry.Recipes.Register(recipe);
        }
    }
}
