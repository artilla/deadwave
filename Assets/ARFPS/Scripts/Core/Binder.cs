using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Binder<T> where T : new()
{
    class Value
    {
        public int reference;
        public T obj;

        public Value(T t)
        {
            this.reference = 0;
            this.obj = t;
        }
    }

    private static readonly Dictionary<System.Type, Value> dic = new Dictionary<System.Type, Value>();

    public static T Bind()
    {
        //Debug.Log("Bind typeof: " + typeof(T));
        if ( !dic.ContainsKey(typeof(T)) )
        {
            //Debug.Log("Bind add: " + typeof(T));
            dic.Add(typeof(T), new Value(new T()));
        } 
        Value value = dic[typeof(T)];
        //Debug.Log("Bind value: " + value.obj + ", ref: " + value.reference);
        value.reference++;
        return value.obj;
    }

    public static void Unbind()
    {
        //Debug.Log("Unbind typeof: " + typeof(T));
        Value value;
        if ( dic.TryGetValue(typeof(T), out value))
        {
            if (value.reference > 1)
            {
                value.reference--;
            }
            else
            {
                //Debug.Log("Bind remove: " + typeof(T));
                dic.Remove(typeof(T));
            }
        }
        //Debug.Log("Unbind value: " + value.obj + ", ref: " + value.reference );
    }
}
