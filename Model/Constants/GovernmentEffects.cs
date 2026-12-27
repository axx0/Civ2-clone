namespace Model.Constants
{
    /// <summary>
    /// What the rules of a government are made of. The values are set from the scripts (governments.lua), like the effects
    /// of improvements: <c>civ.getGovernment(n).Effects.Add(civ.core.GovernmentEffects.MaxRate, 70)</c>.
    /// </summary>
    public enum GovernmentEffects
    {
        Unknown = 0,

        /// <summary>The highest percentage the tax, luxury and science rates can be set to (the sliders of the tax rate window)</summary>
        MaxRate = 1,
    }
}
