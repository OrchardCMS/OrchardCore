using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace OrchardCore.DisplayManagement.Descriptors;

/// <summary>
/// Finds the template that renders a shape type and a set of alternates, and remembers it. The templates of a set can
/// replace the ones of another one.
/// </summary>
internal sealed class ShapeBindings
{
    private const string Separator = "__";

    // Alternates can hold unbounded values, for instance an identifier.
    private const int MaxResolved = 10_000;

    private readonly Func<string, ShapeBinding> _find;
    private readonly ShapeBindings _next;
    private readonly ConcurrentDictionary<Key, ShapeBinding> _resolved = new();
    private readonly ConditionalWeakTable<ShapeTemplates, ShapeBindings> _overrides = [];
    private int _count;

    public ShapeBindings(IDictionary<string, ShapeBinding> bindings)
    {
        _find = name => bindings.TryGetValue(name, out var binding) ? binding : null;
    }

    private ShapeBindings(ShapeTemplates templates, ShapeBindings next)
    {
        _find = name => templates.Templates.TryGetValue(name, out var binding) ? binding : null;
        _next = next;
    }

    /// <summary>
    /// Returns the bindings where some templates have the priority over these ones.
    /// </summary>
    public ShapeBindings WithTemplates(ShapeTemplates templates)
        => _overrides.GetValue(templates, templates => new ShapeBindings(templates, this));

    /// <summary>
    /// Returns the template of a shape, or <see langword="null"/>.
    /// </summary>
    public ShapeBinding Resolve(string shapeType, AlternateSet alternates)
    {
        var key = new Key(shapeType, alternates);

        if (_resolved.TryGetValue(key, out var binding))
        {
            return binding;
        }

        binding = ResolveCore(shapeType, alternates);

        if (_resolved.TryAdd(key, binding) && Interlocked.Increment(ref _count) > MaxResolved)
        {
            _resolved.Clear();
            _count = 0;
        }

        return binding;
    }

    private ShapeBinding ResolveCore(string shapeType, AlternateSet alternates)
    {
        // The last alternate has the highest priority.
        for (var i = alternates.Count - 1; i >= 0; i--)
        {
            if (Find(alternates[i]) is { } binding)
            {
                return binding;
            }
        }

        // The shape type itself may be a long name that falls back to a shorter one at each double underscore.
        while (true)
        {
            if (Find(shapeType) is { } binding)
            {
                return binding;
            }

            var index = shapeType.LastIndexOf(Separator, StringComparison.Ordinal);

            if (index <= 0)
            {
                return null;
            }

            shapeType = shapeType[..index];
        }
    }

    private ShapeBinding Find(string name) => _find(name) ?? _next?.Find(name);

    private readonly struct Key : IEquatable<Key>
    {
        private readonly string _shapeType;
        private readonly AlternateSet _alternates;

        public Key(string shapeType, AlternateSet alternates)
        {
            _shapeType = shapeType;
            _alternates = alternates;
        }

        public bool Equals(Key other)
            => string.Equals(_shapeType, other._shapeType, StringComparison.Ordinal) && _alternates.Equals(other._alternates);

        public override bool Equals(object obj) => obj is Key key && Equals(key);

        public override int GetHashCode()
            => HashCode.Combine(_shapeType.GetHashCode(), _alternates.GetHashCode());
    }
}
