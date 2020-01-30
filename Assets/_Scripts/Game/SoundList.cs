using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SoundList", menuName = "ARFPS/Create Sound List", order = 1)]
public class SoundList : ScriptableObject, IList<AudioClip> 
{
    public AudioClip[] sounds;

	public int Count
    {
		get { return sounds.Length; }
    }

	public bool IsReadOnly
    {
        get { return true; }
    }

	public AudioClip this[int i]
    {
		get { return sounds[i]; }
    }

	AudioClip IList<AudioClip>.this[int i]
    {
        get { return sounds[i]; }
        set { throw new NotSupportedException("Level List is read only"); }
    }

	public bool Contains(AudioClip item)
    {
        return IndexOf(item) >= 0;
    }

	public int IndexOf(AudioClip item)
    {
        if (item == null)
        {
            return -1;
        }

	    for (int i = 0; i < sounds.Length; ++i)
        {
		    if (sounds[i] == item)
            {
                return i;
            }
        }

        return -1;
    }

	IEnumerator IEnumerable.GetEnumerator()
    {
        return sounds.GetEnumerator();
    }

	public IEnumerator<AudioClip> GetEnumerator()
    {
		return ((IList<AudioClip>) sounds).GetEnumerator();
    }

	void ICollection<AudioClip>.CopyTo(AudioClip[] array, int arrayIndex)
    {
        sounds.CopyTo(array, arrayIndex);
    }

	void IList<AudioClip>.Insert(int index, AudioClip item)
    {
		throw new NotSupportedException("Sound List is read only");
    }

	void IList<AudioClip>.RemoveAt(int index)
    {
		throw new NotSupportedException("Sound List is read only");
    }

	void ICollection<AudioClip>.Add(AudioClip item)
    {
		throw new NotSupportedException("Sound List is read only");
    }

	void ICollection<AudioClip>.Clear()
    {
        throw new NotSupportedException("Level List is read only");
    }

	bool ICollection<AudioClip>.Remove(AudioClip item)
    {
        throw new NotSupportedException("Level List is read only");
    }
}
