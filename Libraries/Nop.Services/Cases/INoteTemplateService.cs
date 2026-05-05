using Nop.Core;
using Nop.Core.Domain.Cases;

namespace Nop.Services.Cases;

/// <summary>
/// Note template service interface
/// </summary>
public partial interface INoteTemplateService
{
    /// <summary>
    /// Delete a note template
    /// </summary>
    /// <param name="noteTemplate">Note template</param>
    Task DeleteNoteTemplate(NoteTemplate noteTemplate);

    /// <summary>
    /// Gets a note template
    /// </summary>
    /// <param name="noteTemplateId">Note template identifier</param>
    /// <returns>Note template</returns>
    Task<NoteTemplate> GetNoteTemplateById(int noteTemplateId);

    /// <summary>
    /// Gets a note template
    /// </summary>
    /// <param name="note">Note</param>
    /// <returns>Note template</returns>
    Task<NoteTemplate> GetNoteTemplateByNote(string note);

    /// <summary>
    /// Gets a note template
    /// </summary>
    /// <param name="name">Name</param>
    /// <returns>Note template</returns>
    Task<NoteTemplate> GetNoteTemplateByNoteName(string name);

    /// <summary>
    /// Gets all note template 
    /// </summary>
    /// <param name="name">Note name if not have value load all</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>Contact person informations</returns>
    Task<IPagedList<NoteTemplate>> GetAllNoteTemplates(string name = null, int pageIndex = 0, int pageSize = int.MaxValue);

    /// <summary>
    /// Inserts a note template
    /// </summary>
    /// <param name="noteTemplate">Note template</param>
    Task InsertNoteTemplate(NoteTemplate noteTemplate);

    /// <summary>
    /// Updates the note template
    /// </summary>
    /// <param name="noteTemplate">Note template</param>
    Task UpdateNoteTemplate(NoteTemplate noteTemplate);
}