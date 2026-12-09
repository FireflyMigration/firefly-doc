using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.Data.Advanced
{
   
    
    /// <summary>
    /// Represents a collection of entities
    /// </summary>
[DebuggerTypeProxy(typeof(EntitiesForDebugger))]
    [DebuggerDisplay("Count = {Count}")]
    public class EntityCollection :IEnumerable<Entity>
    {

        class EntitiesForDebugger
        {
            EntityCollection _parent;

            public EntitiesForDebugger(EntityCollection parent)
            {
                _parent = parent;
            }
            [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
            [Obfuscation]
            public Entity[] Keys
            {
                get { return _parent._entities.ToArray(); }
            }

        }

        Action<Entity> _onAddEntity;

        internal EntityCollection(Action<Entity> onAddEntity)
        {
            _onAddEntity = onAddEntity;
        }

        List<Entity> _entities = new List<Entity>();
        /// <summary>
        /// Returns the Entity at the specified index
        /// </summary>
        /// <param name="index">The index for the entity</param>
        /// <returns>The entity at the specified index</returns>
        public Entity this[int index]
        {
            get { return _entities[index]; }
        }
        /// <summary>
        /// Returns the number of entities in this collection
        /// </summary>
        [Obfuscation]
        public int Count
        {
            get { return _entities.Count; }
        }
        /// <summary>
        /// Adds an entity to the collection
        /// </summary>
        /// <param name="entity">The entity to add</param>
        public void Add(Entity entity)
        {
            if (_entities.Contains(entity))
                throw new ArgumentException("Entity already in the entities collection");
            entity.YouWereAddedToATask();
            _entities.Add(entity);
            _onAddEntity(entity);
        }

        public IEnumerator<Entity> GetEnumerator()
        {
            return _entities.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _entities.GetEnumerator();
        }

        internal void BeginTask(Func<bool> useOptimisticConcurrency, Action<Action> collector, MonitoredDatabaseClient monitor, Func<IRowsSource, IRowsSource> wrapRowsSource)
        {
            foreach (Entity entity in _entities)
            {
                entity.StartTask(useOptimisticConcurrency, collector, monitor, wrapRowsSource);
            }
        }

        internal void AfterFormDisplay(MonitoredDatabaseClient monitor)
        {
            foreach (var item in _entities)
            {
                item.InternalAfterDisplayForm(monitor);
            }
        }
    }
}
