using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Blogs;
using Nop.Core.Domain.Cases;
using Nop.Data;
using Nop.Services.Stores;

namespace Nop.Services.Cases;

/// <summary>
/// Note template service
/// </summary>
public partial class NoteTemplateService : INoteTemplateService
{
    #region Fields

    protected readonly IRepository<NoteTemplate> _noteTemplateRepository;
    protected readonly IStaticCacheManager _staticCacheManager;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public NoteTemplateService(IRepository<NoteTemplate> noteTemplateRepository,
        IStaticCacheManager staticCacheManager,
        IStoreMappingService storeMappingService,
        IWorkContext workContext)
    {
        _noteTemplateRepository = noteTemplateRepository;
        _staticCacheManager = staticCacheManager;
        _storeMappingService = storeMappingService;
        _workContext = workContext;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Delete a note template
    /// </summary>
    /// <param name="noteTemplate">Note template</param>
    public virtual async Task DeleteNoteTemplate(NoteTemplate noteTemplate)
    {
        if (noteTemplate == null)
            throw new ArgumentNullException(nameof(noteTemplate));

        await _noteTemplateRepository.DeleteAsync(noteTemplate);
    }

    /// <summary>
    /// Gets a note template
    /// </summary>
    /// <param name="noteTemplateId">Note template identifier</param>
    /// <returns>Note template</returns>
    public virtual async Task<NoteTemplate> GetNoteTemplateById(int noteTemplateId)
    {
        if (noteTemplateId == 0)
            return null;

        return await _noteTemplateRepository.GetByIdAsync(noteTemplateId, cache => default);
    }

    /// <summary>
    /// Gets a note template
    /// </summary>
    /// <param name="note">Note</param>
    /// <returns>Note template</returns>
    public virtual async Task<NoteTemplate> GetNoteTemplateByNote(string note)
    {
        var query = from no in _noteTemplateRepository.Table
                    where no.Note == note
                    select no;
        return await query.FirstOrDefaultAsync();
    }

    /// <summary>
    /// Gets a note template
    /// </summary>
    /// <param name="name">Name</param>
    /// <returns>Note template</returns>
    public virtual async Task<NoteTemplate> GetNoteTemplateByNoteName(string name)
    {
        var query = from no in _noteTemplateRepository.Table
                    where no.Name == name
                    select no;
        return await query.FirstOrDefaultAsync();
    }

    /// <summary>
    /// Gets all note template 
    /// </summary>
    /// <param name="note">Note name if not have value load all</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>Contact person informations</returns>
    public virtual async Task<IPagedList<NoteTemplate>> GetAllNoteTemplates(string name = null, int pageIndex = 0, int pageSize = int.MaxValue)
    {
        var query = _noteTemplateRepository.Table;
        if (!string.IsNullOrEmpty(name))
            query = query.Where(x => x.Name.Contains(name));

        query = query.OrderByDescending(con => con.CreatedOnUtc);
        var players = await query.ToPagedListAsync(pageIndex, pageSize);
        return players;
    }

    /// <summary>
    /// Inserts a note template
    /// </summary>
    /// <param name="noteTemplate">Note template</param>
    public virtual async Task InsertNoteTemplate(NoteTemplate noteTemplate)
    {
        if (noteTemplate == null)
            throw new ArgumentNullException(nameof(noteTemplate));

        var customer = await _workContext.GetCurrentCustomerAsync();
        noteTemplate.CreatedOnUtc = DateTime.UtcNow;
        noteTemplate.UpdatedOnUtc = DateTime.UtcNow;
        noteTemplate.CreatedBy = customer.Id;
        noteTemplate.UpdatedBy = customer.Id;
        await _noteTemplateRepository.InsertAsync(noteTemplate);
    }

    /// <summary>
    /// Updates the note template
    /// </summary>
    /// <param name="noteTemplate">Note template</param>
    public virtual async Task UpdateNoteTemplate(NoteTemplate noteTemplate)
    {
        if (noteTemplate == null)
            throw new ArgumentNullException(nameof(noteTemplate));

        var customer = await _workContext.GetCurrentCustomerAsync();
        noteTemplate.UpdatedOnUtc = DateTime.UtcNow;
        noteTemplate.UpdatedBy = customer.Id;
        await _noteTemplateRepository.UpdateAsync(noteTemplate);
    }

    #endregion
}