// Image resize helper for client-side image processing
window.imageResizer = {
    // Resize image to thumbnail (200x200)
    resizeToThumbnail: async function (imageDataUrl) {
        return await this.resizeImage(imageDataUrl, 200, 200, true);
    },
    
    // Resize image to medium size (800px max dimension)
    resizeToMedium: async function (imageDataUrl) {
        return await this.resizeImage(imageDataUrl, 800, 800, false);
    },
    
    // Core resize function
    resizeImage: async function (imageDataUrl, maxWidth, maxHeight, crop = false) {
        return new Promise((resolve, reject) => {
            try {
                const img = new Image();
                img.onload = function () {
                    const canvas = document.createElement('canvas');
                    const ctx = canvas.getContext('2d');
                    
                    let width = img.width;
                    let height = img.height;
                    
                    if (crop) {
                        // Crop to square (for thumbnail)
                        const size = Math.min(width, height);
                        canvas.width = maxWidth;
                        canvas.height = maxHeight;
                        
                        const offsetX = (width - size) / 2;
                        const offsetY = (height - size) / 2;
                        
                        ctx.drawImage(img, offsetX, offsetY, size, size, 0, 0, maxWidth, maxHeight);
                    } else {
                        // Preserve aspect ratio (for medium size)
                        if (width > height) {
                            if (width > maxWidth) {
                                height *= maxWidth / width;
                                width = maxWidth;
                            }
                        } else {
                            if (height > maxHeight) {
                                width *= maxHeight / height;
                                height = maxHeight;
                            }
                        }
                        
                        canvas.width = width;
                        canvas.height = height;
                        ctx.drawImage(img, 0, 0, width, height);
                    }
                    
                    resolve(canvas.toDataURL('image/jpeg', 0.9));
                };
                
                img.onerror = function (error) {
                    reject(error);
                };
                
                img.src = imageDataUrl;
            } catch (error) {
                reject(error);
            }
        });
    },
    
    // Read file as data URL
    readFileAsDataUrl: function (fileInput) {
        return new Promise((resolve, reject) => {
            if (!fileInput.files || fileInput.files.length === 0) {
                reject('No file selected');
                return;
            }
            
            const file = fileInput.files[0];
            const reader = new FileReader();
            
            reader.onload = function (e) {
                resolve(e.target.result);
            };
            
            reader.onerror = function (error) {
                reject(error);
            };
            
            reader.readAsDataURL(file);
        });
    }
};
