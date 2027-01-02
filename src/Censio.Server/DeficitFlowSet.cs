using System.Numerics;

namespace Censio.Server;

/// <summary>
/// A set of the suppliers or consumers of a <see cref="DeficitFlow" />, one bit each.
/// </summary>
internal sealed class DeficitFlowSet
{
    #region Constants

    /// <summary>
    /// The number of bits of a word.
    /// </summary>
    private const int WordBits = 64;

    #endregion // Constants

    #region Fields

    /// <summary>
    /// The bits.
    /// </summary>
    private readonly ulong[] _words;

    #endregion // Fields

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DeficitFlowSet" /> class without members.
    /// </summary>
    /// <param name="size">The number of possible members, numbered from 0</param>
    public DeficitFlowSet(int size)
    {
        _words = new ulong[(size + WordBits - 1) / WordBits];
    }

    #endregion // Constructors

    #region Methods

    /// <summary>
    /// Adds a member.
    /// </summary>
    /// <param name="member">The member</param>
    public void Add(int member)
    {
        _words[member / WordBits] |= 1UL << (member % WordBits);
    }

    /// <summary>
    /// Removes a member.
    /// </summary>
    /// <param name="member">The member</param>
    public void Remove(int member)
    {
        _words[member / WordBits] &= ~(1UL << (member % WordBits));
    }

    /// <summary>
    /// Tells whether a value is a member.
    /// </summary>
    /// <param name="member">The value</param>
    /// <returns><see langword="true" /> when the set holds it</returns>
    public bool Contains(int member)
    {
        return (_words[member / WordBits] & (1UL << (member % WordBits))) != 0;
    }

    /// <summary>
    /// Adds the members of another set of the same size.
    /// </summary>
    /// <param name="other">The other set</param>
    public void UnionWith(DeficitFlowSet other)
    {
        for (var word = 0; word < _words.Length; word++)
        {
            _words[word] |= other._words[word];
        }
    }

    /// <summary>
    /// Removes the members of another set of the same size.
    /// </summary>
    /// <param name="other">The other set</param>
    public void ExceptWith(DeficitFlowSet other)
    {
        for (var word = 0; word < _words.Length; word++)
        {
            _words[word] &= ~other._words[word];
        }
    }

    /// <summary>
    /// Gives the smallest member.
    /// </summary>
    /// <returns>The member, or -1 for an empty set</returns>
    public int First()
    {
        return FirstCommon(this);
    }

    /// <summary>
    /// Gives the smallest member that another set of the same size holds too.
    /// </summary>
    /// <param name="other">The other set</param>
    /// <returns>The member, or -1 when the sets share none</returns>
    public int FirstCommon(DeficitFlowSet other)
    {
        for (var word = 0; word < _words.Length; word++)
        {
            var common = _words[word] & other._words[word];

            if (common != 0)
            {
                return (word * WordBits) + BitOperations.TrailingZeroCount(common);
            }
        }

        return -1;
    }

    /// <summary>
    /// Gives the members, smallest first.
    /// </summary>
    /// <returns>The members</returns>
    public IEnumerable<int> Members()
    {
        for (var word = 0; word < _words.Length; word++)
        {
            for (var rest = _words[word]; rest != 0; rest &= rest - 1)
            {
                yield return (word * WordBits) + BitOperations.TrailingZeroCount(rest);
            }
        }
    }

    #endregion // Methods
}